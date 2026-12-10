#!/usr/bin/env python3
"""
Splits one announcer recording per language into one clip per line: the track titles plus "Bravo!" and "Pfui!".

Speak the lines in this order, with a clear pause (about half a second) between them:
    starter, sunset, desert, dune, skyline, aurora, rooftop, magma, glacier, canyon, bravo, pfui
(e.g. English: "Starter Track, Sunset Lagoon, Desert Mirage, ..., Bravo!, Boo!").

The files are named by the id of the line, not by its text, so a renamed title (like the German
"Schluchtsprung") keeps its file and every language uses the same names. The id is the middle part of the
localization key: track.sunset.name -> sunset.wav. The game finds a track's clip from its TrackDefinition's
nameKey the same way.

The script cuts at the longest pauses (so a short breath inside a title, e.g. at a hyphen, is not a cut),
trims the silence, adds tiny fades, makes all lines of a language equally loud and writes 48 kHz, mono,
16-bit WAV files - the same processing as split_countdown.py.

Usage (needs numpy and soundfile; Applio's Python has both), from the repository root:
    python Tools/Audio/split_announcer.py de.wav --lang de
        -> Assets/Resources/Announcer/de/starter.wav, sunset.wav, ..., bravo.wav, pfui.wav
    python Tools/Audio/split_announcer.py recordings/          (every <lang>.wav in the folder)
    python Tools/Audio/split_announcer.py de.wav --lang de --lines bravo,pfui
        (a recording with only some lines, in the given order)
    python Tools/Audio/split_announcer.py --boost Assets/Resources/Announcer
        (no splitting: makes the existing clips of every language louder, in place)
"""
import argparse
import os
import sys

import numpy as np
import soundfile as sf

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from split_countdown import (LANGS, TARGET_RATE, clean, loud_mask, loudness_db,  # noqa: E402
                             make_loud, resample, to_mono)

# Recording order. Ids = middle part of the localization keys (track.<id>.name, result.<id>).
LINES = ("starter", "sunset", "desert", "dune", "skyline", "aurora", "rooftop", "magma", "glacier", "canyon",
         "bravo", "pfui")


def split_n(x, rate, threshold_db, min_gap, n):
    """Returns n (start, end) sample ranges, cut at the n-1 longest pauses."""
    loud = loud_mask(x, rate, threshold_db)
    idx = np.flatnonzero(loud)
    if len(idx) == 0:
        raise ValueError("the file is silent")
    if n == 1:
        return [(idx[0], idx[-1] + 1)]
    # Pauses = runs of quiet samples between the first and the last loud sample
    edges = np.diff(loud[idx[0]:idx[-1] + 1].astype(np.int8))
    starts = np.flatnonzero(edges == -1) + 1 + idx[0]
    ends = np.flatnonzero(edges == 1) + 1 + idx[0]
    gaps = [(s, e) for s, e in zip(starts, ends) if e - s >= min_gap * rate]
    if len(gaps) < n - 1:
        raise ValueError(f"found {len(gaps) + 1} line(s), expected {n} "
                         "(leave clear pauses between the lines, or lower --min-gap / raise --threshold-db)")
    chosen = sorted(sorted(gaps, key=lambda g: g[1] - g[0])[-(n - 1):])
    shortest_cut = min(e - s for s, e in chosen) / rate
    runner_up = sorted((e - s for s, e in gaps), reverse=True)[n - 1] / rate if len(gaps) >= n else 0.0
    if runner_up > 0.7 * shortest_cut:
        print(f"  note: a pause inside a line ({runner_up:.2f} s) is almost as long as the shortest pause "
              f"between lines ({shortest_cut:.2f} s) - check the clips")
    bounds = [idx[0]] + [c for g in chosen for c in g] + [idx[-1] + 1]
    return list(zip(bounds[0::2], bounds[1::2]))


def process(path, lang, lines, out_root, threshold_db, min_gap, peak_db, target_db):
    x, rate = sf.read(path, dtype="float32", always_2d=False)
    x = resample(to_mono(x), rate)
    rate = TARGET_RATE
    ranges = split_n(x, rate, threshold_db, min_gap, len(lines))
    pre, post = int(0.005 * rate), int(0.08 * rate)
    clips = [clean(x[max(0, s - pre):min(len(x), e + post)], rate) for s, e in ranges]
    clips = make_loud(clips, rate, target_db, peak_db)
    folder = os.path.join(out_root, lang)
    os.makedirs(folder, exist_ok=True)
    for name, clip in zip(lines, clips):
        sf.write(os.path.join(folder, name + ".wav"), clip, rate, subtype="PCM_16")
        print(f"{lang}/{name}.wav  {len(clip) / rate:.2f} s")


def boost(root, lines, target_db, ceiling_db):
    """Makes the existing clips under root/<lang>/ louder, in place (one gain per language)."""
    for lang in LANGS:
        paths = [os.path.join(root, lang, name + ".wav") for name in lines]
        paths = [p for p in paths if os.path.isfile(p)]
        if not paths:
            continue
        clips = []
        for p in paths:
            x, rate = sf.read(p, dtype="float32", always_2d=False)
            clips.append(resample(to_mono(x), rate))
        for p, before, c in zip(paths, clips, make_loud(clips, TARGET_RATE, target_db, ceiling_db)):
            sf.write(p, c, TARGET_RATE, subtype="PCM_16")
            print(f"{lang}/{os.path.basename(p)}  {loudness_db(before, TARGET_RATE):6.1f} -> "
                  f"{loudness_db(c, TARGET_RATE):6.1f} dB")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("input", help="a recording (e.g. de.wav) or a folder of <lang>.wav recordings")
    p.add_argument("--lang", help="language code for a single file (default: the file name, e.g. de.wav -> de)")
    p.add_argument("--lines", default=",".join(LINES),
                   help="comma-separated ids of the lines in the recording, in spoken order (default: all)")
    p.add_argument("--out", default=os.path.join("Assets", "Resources", "Announcer"), help="output root folder")
    p.add_argument("--threshold-db", type=float, default=-40, help="quieter than this (dB below the peak) counts as pause")
    p.add_argument("--min-gap", type=float, default=0.15, help="shortest pause between two lines (s)")
    p.add_argument("--peak-db", type=float, default=-1, help="limiter ceiling: no sample goes above this (dBFS)")
    p.add_argument("--loudness-db", type=float, default=-9,
                   help="loudness of the loudest line (RMS of the voiced part, dBFS). Higher = louder")
    p.add_argument("--boost", action="store_true", help="don't split: make the clips already in INPUT/<lang>/ louder")
    a = p.parse_args()

    lines = [s.strip().lower() for s in a.lines.split(",") if s.strip()]
    unknown = [s for s in lines if s not in LINES]
    if unknown:
        p.error(f"unknown line id(s): {', '.join(unknown)} (known: {', '.join(LINES)})")

    if a.boost:
        boost(a.input, lines, a.loudness_db, a.peak_db)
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
            process(path, lang, lines, a.out, a.threshold_db, a.min_gap, a.peak_db, a.loudness_db)
        except Exception as e:  # keep going with the other languages
            failed += 1
            print(f"FAILED {path}: {e}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
