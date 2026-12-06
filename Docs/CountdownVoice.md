# Start countdown – voice lines

Before every race the game calls "Ready – Set – Go" in the chosen game language. Each language uses its own usual
start call (not a word-for-word translation). The bikes are released exactly when **go** starts playing.

## Files

Put one clip per call into a `Resources` folder:

```
Assets/Resources/Countdown/<code>/ready.wav
Assets/Resources/Countdown/<code>/set.wav
Assets/Resources/Countdown/<code>/go.wav
```

Codes: `de en fr it es ja zh ko ru`. Any format Unity imports works (`.wav` is safest on Quest); the import rules
make them mono and preload them.

- **No silence at the start** of a clip – the call should begin the moment the file starts.
- Keep **ready** and **set** under about 0.9 s (the calls are 1 s apart by default, `RaceManager > Countdown Step`).
- **go** may ring out longer.
- A language without files beeps instead (two beeps, a high one for "Go"). Missing single files beep too.

## Lines

The same texts appear big on the HUD (`StringTable`, keys `countdown.ready / set / go`, in capitals there).

```json
{
  "de": { "ready": "Achtung!",        "set": "Fertig!",    "go": "Los!" },
  "en": { "ready": "Ready!",          "set": "Set!",       "go": "Go!" },
  "fr": { "ready": "À vos marques !", "set": "Prêts !",    "go": "Partez !" },
  "it": { "ready": "Pronti!",         "set": "Partenza!",  "go": "Via!" },
  "es": { "ready": "¡Preparados!",    "set": "¡Listos!",   "go": "¡Ya!" },
  "ja": { "ready": "いくぞ！",          "set": "よーい！",     "go": "ドン！" },
  "zh": { "ready": "各就各位！",        "set": "预备！",       "go": "出发！" },
  "ko": { "ready": "제자리에!",        "set": "준비!",       "go": "출발!" },
  "ru": { "ready": "На старт!",       "set": "Внимание!",  "go": "Марш!" }
}
```

## Recording all three in one go

Say or generate the whole countdown as one file per language, with clear pauses between the calls,
then let `Tools/Audio/split_countdown.py` cut it into the three clips (it cuts at the two longest pauses,
trims the silence, makes the calls loud with a compressor + limiter (`--loudness-db`, default -9) and writes 48 kHz mono 16-bit WAV):

```
python Tools/Audio/split_countdown.py recordings/      # recordings/de.wav, ja.wav ... -> Assets/Resources/Countdown/<lang>/
python Tools/Audio/split_countdown.py take3.wav --lang fr
python Tools/Audio/split_countdown.py --boost Assets/Resources/Countdown   # existing clips too quiet: louder in place
```

Prompts (the "..." make the pauses):

| Lang | Prompt |
| --- | --- |
| de | Achtung... Fertig... Los! |
| en | Ready... Set... Go! |
| fr | À vos marques... Prêts... Partez ! |
| it | Pronti... Partenza... Via! |
| es | ¡Preparados... Listos... Ya! |
| ja | いくぞ…… よーい…… ドン！ |
| zh | 各就各位…… 预备…… 出发！ |
| ko | 제자리에... 준비... 출발! |
| ru | На старт... Внимание... Марш! |

Source and licence: recorded / voice-cloned by Hanjo from his own voice (see README credits).
