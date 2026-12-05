# App icons

## In Unity (recommended)

1. **HoverRacer > App Icons > Edit Shot Settings** creates/selects `Assets/HoverRacer/Icons/IconShotSettings.asset`.
   Pick the bike, rider lean, bank angle, camera angle, field of view, lights, background and the image sizes there.
2. **HoverRacer > App Icons > Render Shots** renders every output into `StoreArt/Renders/` (PNG, transparent or solid colour).
   The defaults are an `Icon` (2048, transparent) and the Meta store covers (square, landscape, portrait, hero, mini).
   Add the game title to the covers in an image editor (Meta requires it).
3. **HoverRacer > App Icons > Build Icons From Render** turns `StoreArt/Renders/Icon.png` into all app icons
   (background picture from the settings + glow + bike), writes the Meta store icons to `StoreArt/Quest/`
   and assigns everything in the Player Settings. **Render Shots And Build Icons** does both steps.

Commit `ProjectSettings/ProjectSettings.asset` and the changed icon files afterwards.

## From a screenshot (first version)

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
