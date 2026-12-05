#!/usr/bin/env python3
"""
Splits one recording of the whole countdown ("Ready... Set... Go!") into the three clips the game plays:
ready.wav, set.wav and go.wav (see Docs/CountdownVoice.md and Scripts/Audio/CountdownVoice.cs).

It finds the two longest pauses, cuts there, trims the silence around each call (so a call starts the
moment its file starts), adds tiny fades against clicks, normalises the loudness of the three calls together
and writes 48 kHz, mono, 16-bit WAV files.

Usage (needs numpy and soundfile; Applio's Python has both):
    python split_countdown.py de.wav --lang de
        -> Assets/Resources/Countdown/de/ready.wav, set.wav, go.wav
    python split_countdown.py recordings/              (every <lang>.wav in the folder, e.g. recordings/ja.wav)
    python split_countdown.py de.wav --lang de --out D:/somewhere/Countdown --threshold-db -35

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


def process(path, lang, out_root, threshold_db, min_gap, peak_db):
    x, rate = sf.read(path, dtype="float32", always_2d=False)
    x = resample(to_mono(x), rate)
    rate = TARGET_RATE
    ranges = split_three(x, rate, threshold_db, min_gap)
    pre, post = int(0.005 * rate), int(0.06 * rate)
    clips = [clean(x[max(0, s - pre):min(len(x), e + post)], rate) for s, e in ranges]
    # One gain for all three, so "Go" keeps its punch relative to "Ready"
    peak = max(np.abs(c).max() for c in clips)
    gain = 10 ** (peak_db / 20) / peak if peak > 0 else 1.0
    folder = os.path.join(out_root, lang)
    os.makedirs(folder, exist_ok=True)
    for step, clip in zip(STEPS, clips):
        target = os.path.join(folder, step + ".wav")
        sf.write(target, np.clip(clip * gain, -1, 1), rate, subtype="PCM_16")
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
    p.add_argument("--peak-db", type=float, default=-1, help="loudest point of the three clips (dBFS)")
    a = p.parse_args()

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
            process(path, lang, a.out, a.threshold_db, a.min_gap, a.peak_db)
        except Exception as e:  # keep going with the other languages
            failed += 1
            print(f"FAILED {path}: {e}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
