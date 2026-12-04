# App icons

`make_icons.py` turns a cut-out image of rider + bike (RGBA PNG) into all app icon images:

```
python3 make_icons.py ../../StoreArt/Source/RiderBike_Cutout.png out/
```

It draws the neon grid background, adds a magenta rim glow around the subject and writes:

| File | Used for |
|---|---|
| `AppIcon_1024.png` | Default icon, all iOS sizes (opaque, as Apple requires), Android legacy |
| `AppIcon_Round_1024.png` | Android round icon |
| `AppIcon_Adaptive_Background_1024.png` / `_Foreground_` | Android adaptive icon (subject inside the 66 % safe zone) |
| `Quest_StoreIcon_512.png` | Meta Horizon Store icon (upload in the developer dashboard) |
| `Quest_SpatialIcon_Background_180.png` / `_Foreground_` | Meta spatialized icon (dashboard) |

Copy the `AppIcon_*` files to `Assets/HoverRacer/Icons/` and run **HoverRacer > App Icons > Apply To Player Settings** in Unity.

The current cut-out was made from an in-game screenshot: background removed with rembg (BiRefNet model), upscaled 4x with Real-ESRGAN x4plus.
