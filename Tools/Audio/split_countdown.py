#!/usr/bin/env python3
"""
Splits one recording of the whole countdown ("Ready... Set... Go!") into the three clips the game plays:
ready.wav, set.wav and go.wav (see Docs/CountdownVoice.md and Scripts/Audio/CountdownVoice.cs).

It finds the two longest pauses, cuts there, trims the silence around each call (so a call starts the
moment its file starts), adds tiny fades against clicks, makes the calls loud (gain to a target loudness,
then a peak limiter so nothing clips) and writes 48 kHz, mono, 16-bit WAV files.

Usage (needs numpy and soundfile; Applio's Python has both):
    python split_countdown.py de.wav --lang de
        -> Assets/Resources/Countdown/de/ready.wav, set.wav, go.wav
    python split_countdown.py recordings/              (every <lang>.wav in the folder, e.g. recordings/ja.wav)
    python split_countdown.py de.wav --lang de --out D:/somewhere/Countdown --threshold-db -35
    python split_countdown.py --boost Assets/Resources/Countdown
        (no splitting: makes the existing ready/set/go clips of every language louder, in place)

Run it from the repository root, or pass --out.
"""
import argparse
import os
import sys

import numpy as np
import soundfile as sf

LANGS = ("de", "en", "fr", "it", "es", "ja", "zh", "ko", "ru")
STEPS = ("ready", "set", "go")
TARGET_RATE = 48000


def to_mono(x):
    return x.mean(axis=1) if x.ndim > 1 else x


def resample(x, rate):
    """Resample to 48 kHz (polyphase filter when scipy is there, linear interpolation otherwise)."""
    if rate == TARGET_RATE:
        return x
    try:
        from math import gcd
        from scipy.signal import resample_poly
        g = gcd(rate, TARGET_RATE)
        return resample_poly(x, TARGET_RATE // g, rate // g).astype(np.float32)
    except ImportError:
        n = int(round(len(x) * TARGET_RATE / rate))
        return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x).astype(np.float32)


def loud_mask(x, rate, threshold_db):
    """True where the 20 ms RMS envelope is above the threshold (relative to the peak)."""
    win = max(1, int(0.02 * rate))
    rms = np.sqrt(np.convolve(x * x, np.ones(win) / win, mode="same"))
    peak = rms.max()
    if peak <= 0:
        return np.zeros(len(x), dtype=bool)
    return rms > peak * 10 ** (threshold_db / 20)


def split_three(x, rate, threshold_db, min_gap):
    """Returns three (start, end) sample ranges, cut at the two longest pauses."""
    loud = loud_mask(x, rate, threshold_db)
    idx = np.flatnonzero(loud)
    if len(idx) == 0:
        raise ValueError("the file is silent")
    # Pauses = runs of quiet samples between the first and the last loud sample
    gaps = []
    start = None
    for i in range(idx[0], idx[-1] + 1):
        if not loud[i]:
            if start is None:
                start = i
        elif start is not None:
            gaps.append((start, i))
            start = None
    gaps = [g for g in gaps if g[1] - g[0] >= min_gap * rate]
    if len(gaps) < 2:
        raise ValueError(f"found {len(gaps)} pause(s) of at least {min_gap:.2f} s, need 2 "
                         "(speak with clear pauses, or lower --min-gap / raise --threshold-db)")
    two = sorted(sorted(gaps, key=lambda g: g[1] - g[0])[-2:])
    return [(idx[0], two[0][0]), (two[0][1], two[1][0]), (two[1][1], idx[-1] + 1)]


def clean(clip, rate, fade_in=0.005, fade_out=0.03):
    """Short fades at both ends against clicks."""
    fi, fo = int(fade_in * rate), int(fade_out * rate)
    out = clip.copy()
    if len(out) > fi:
        out[:fi] *= np.linspace(0, 1, fi)
    if len(out) > fo:
        out[-fo:] *= np.linspace(1, 0, fo)
    return out


def loudness_db(x, rate):
    """RMS level (dBFS) of the voiced part only (20 ms windows above -30 dB of the peak), so pauses don't count."""
    win = max(1, int(0.02 * rate))
    n = len(x) // win
    if n == 0:
        return -120.0
    frames = x[:n * win].reshape(n, win)
    rms = np.sqrt((frames ** 2).mean(axis=1))
    voiced = rms[rms > rms.max() * 10 ** (-30 / 20)]
    return float(20 * np.log10(np.sqrt((voiced ** 2).mean()) + 1e-12))


def limit(x, rate, ceiling_db, attack=0.002, release=0.08):
    """Peak limiter: turns down only the loudest moments so no sample goes above the ceiling."""
    ceiling = 10 ** (ceiling_db / 20)
    need = np.minimum(1.0, ceiling / np.maximum(np.abs(x), 1e-9))
    # Look ahead: start turning down 'attack' seconds before a peak
    look = max(1, int(attack * rate))
    padded = np.concatenate([need, np.ones(look)])
    ahead = np.array([padded[i:i + look + 1].min() for i in range(len(x))]) if len(x) < 20000 else \
        np.minimum.reduce([padded[k:k + len(x)] for k in range(look + 1)])
    # Release: let the gain come back up smoothly
    coef = np.exp(-1.0 / max(1, release * rate))
    gain = np.empty_like(ahead)
    g = 1.0
    for i, target in enumerate(ahead):
        g = target if target < g else target + (g - target) * coef
        gain[i] = g
    return np.clip(x * gain, -ceiling, ceiling)


def compress(x, rate, threshold_db, ratio, attack=0.005, release=0.06):
    """Simple compressor: above the threshold the level rises only 1/ratio as much (evens out loud and soft syllables)."""
    att = np.exp(-1.0 / max(1, attack * rate))
    rel = np.exp(-1.0 / max(1, release * rate))
    power = x.astype(np.float64) ** 2
    env = np.empty_like(power)
    e = 0.0
    for i, p in enumerate(power):
        c = att if p > e else rel
        e = p + (e - p) * c
        env[i] = e
    level = 10 * np.log10(env + 1e-12)
    reduction = np.maximum(0.0, level - threshold_db) * (1.0 - 1.0 / ratio)
    return (x * 10 ** (-reduction / 20)).astype(np.float32)


def make_loud(clips, rate, target_db, ceiling_db, ratio=3.0):
    """
    Loud and even: one gain for all clips of a language (they keep their balance), a compressor that evens out
    syllables, make-up gain to the target loudness, then a peak limiter so nothing clips.
    """
    level = max(loudness_db(c, rate) for c in clips)
    pre = 10 ** ((-18.0 - level) / 20)  # bring the language to a known level first
    squeezed = [compress(c * pre, rate, -26.0, ratio) for c in clips]
    level = max(loudness_db(c, rate) for c in squeezed)
    gain = 10 ** ((target_db - level) / 20)
    return [limit(c * gain, rate, ceiling_db) for c in squeezed]


def boost(root, target_db, ceiling_db):
    """Makes the existing clips under root/<lang>/ louder, in place."""
    for lang in LANGS:
        paths = [os.path.join(root, lang, step + ".wav") for step in STEPS]
        if not all(os.path.isfile(p) for p in paths):
            continue
        clips = []
        for p in paths:
            x, rate = sf.read(p, dtype="float32", always_2d=False)
            clips.append(resample(to_mono(x), rate))
        before = [loudness_db(c, TARGET_RATE) for c in clips]
        for p, c in zip(paths, make_loud(clips, TARGET_RATE, target_db, ceiling_db)):
            sf.write(p, c, TARGET_RATE, subtype="PCM_16")
            print(f"{lang}/{os.path.basename(p)}  {before[paths.index(p)]:6.1f} -> {loudness_db(c, TARGET_RATE):6.1f} dB")


def process(path, lang, out_root, threshold_db, min_gap, peak_db, target_db):
    x, rate = sf.read(path, dtype="float32", always_2d=False)
    x = resample(to_mono(x), rate)
    rate = TARGET_RATE
    ranges = split_three(x, rate, threshold_db, min_gap)
    pre, post = int(0.005 * rate), int(0.06 * rate)
    clips = [clean(x[max(0, s - pre):min(len(x), e + post)], rate) for s, e in ranges]
    clips = make_loud(clips, rate, target_db, peak_db)
    folder = os.path.join(out_root, lang)
    os.makedirs(folder, exist_ok=True)
    for step, clip in zip(STEPS, clips):
        target = os.path.join(folder, step + ".wav")
        sf.write(target, clip, rate, subtype="PCM_16")
        length = len(clip) / rate
        warn = "  <- longer than 0.9 s, may overlap the next call" if step != "go" and length > 0.9 else ""
        print(f"{lang}/{step}.wav  {length:.2f} s{warn}")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("input", help="a recording (e.g. de.wav) or a folder of <lang>.wav recordings")
    p.add_argument("--lang", help="language code for a single file (default: the file name, e.g. de.wav -> de)")
    p.add_argument("--out", default=os.path.join("Assets", "Resources", "Countdown"), help="output root folder")
    p.add_argument("--threshold-db", type=float, default=-40, help="quieter than this (dB below the peak) counts as pause")
    p.add_argument("--min-gap", type=float, default=0.12, help="shortest pause between two calls (s)")
    p.add_argument("--peak-db", type=float, default=-1, help="limiter ceiling: no sample goes above this (dBFS)")
    p.add_argument("--loudness-db", type=float, default=-9,
                   help="loudness of the loudest call (RMS of the voiced part, dBFS). Higher = louder; -12 is gentle, -7 very loud")
    p.add_argument("--boost", action="store_true", help="don't split: make the clips already in INPUT/<lang>/ louder")
    a = p.parse_args()

    if a.boost:
        boost(a.input, a.loudness_db, a.peak_db)
        return

    if os.path.isdir(a.input):
        jobs = [(os.path.join(a.input, f), os.path.splitext(f)[0].lower()) for f in sorted(os.listdir(a.input))
                if os.path.splitext(f)[1].lower() in (".wav", ".flac", ".ogg", ".mp3")]
    else:
        jobs = [(a.input, (a.lang or os.path.splitext(os.path.basename(a.input))[0]).lower())]

    failed = 0
    for path, lang in jobs:
        if lang not in LANGS:
            print(f"skip {path}: '{lang}' is not a game language ({' '.join(LANGS)}); use --lang")
            continue
        try:
            process(path, lang, a.out, a.threshold_db, a.min_gap, a.peak_db, a.loudness_db)
        except Exception as e:  # keep going with the other languages
            failed += 1
            print(f"FAILED {path}: {e}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
