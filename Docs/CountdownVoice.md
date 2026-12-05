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

Source and licence: recorded / voice-cloned by Hanjo from his own voice (see README credits).
