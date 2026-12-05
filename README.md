<div align="center">

# ⚡ SHWUP ⚡

**A neon-drenched VR hoverbike racer for Meta Quest.**

Lean into the curves, tuck for speed, and pedal your way to the podium.

![Unity](https://img.shields.io/badge/Unity-6000.3.29f1-000000?logo=unity&logoColor=white)
![Platform](https://img.shields.io/badge/Platform-Meta%20Quest-1c1e20?logo=meta&logoColor=white)
![XR](https://img.shields.io/badge/XR-OpenXR-ff00ff)
![Render pipeline](https://img.shields.io/badge/Render-URP-00e5ff)
![Languages](https://img.shields.io/badge/Languages-9-ff2fd6)

</div>

---

## 🏍️ What is SHWUP?

SHWUP is a futuristic anti-gravity racing game built for virtual reality. You ride a hoverbike through a
glowing cyberpunk night: magenta grid floors, neon pylons, cyan track edges and loops that turn the world upside down.

You steer with your **body**. Lean your upper body or tilt your head and the bike follows. Duck forward to tuck
and squeeze out a little extra speed. If you own a stationary bike, hook up a Bluetooth cadence sensor and your
legs become the throttle.

It is a hobby and learning project, built step by step in Unity 6.

## ✨ Features

- 🌃 **Neon cyberpunk look**: dark night sky, glowing grid, bloom and neon edges, tuned for Quest performance.
- 🧍 **Lean steering**: steer by leaning your body or tilting your head, or use the thumbstick (or both).
- 🔄 **Loops and banked tracks**: tracks are generated from splines with per-section width, banking, arc
  (flat, half-pipe, tube) and wall height. A built-in **Loop Tool** drops a loop into any track.
- 🤖 **3 AI opponents** that follow the racing line, brake before corners and avoid each other, with a start grid
  and live race positions.
- 🏁 **Configurable races**: choose the number of laps in the options (default **4**, range 1 to 20).
- 🎉 **Result screen**: finish in the top half and get celebrated, finish at the back and get booed.
- 🚴 **Optional cadence sensor drive**: pedal a stationary bike to accelerate (see below).
- 🌍 **9 languages**: English, German, French, Italian, Spanish, Japanese, Chinese, Korean and Russian,
  selectable from a dropdown in the options menu.
- 🖥️ **Title and options menu** in VR, clicked with a controller laser (or the mouse on desktop).
- 🧑‍🚀 **Riders on every bike**: low-poly pilots in suits and helmets painted in the bike's colour. Opponents lean
  into the turns; on your own bike you see your **own body**, whose upper body follows your head
  (switch it off under *Options → My body* if it feels odd).
- 🗺️ **Track and bike selection**: every track and bike is a small data asset in a catalog, so adding your own
  is a matter of a few clicks (see below).
- ⚡ **Pickup pads and extras**: every pad glows in the colour of the extra it holds (orange = **Turbo**, a short
  burst of top speed; blue = **Shield**, swallows crashes for a few seconds; green = **Autopilot**, the bike drives itself for 5 seconds
  and hands control back smoothly, a welcome break from pedalling; red = **Seeker missile**, follows the track to
  the next bike ahead; magenta = **Shockwave**, hits every bike around you), so you can pick your line.
  A missile or shockwave hit costs energy and cuts the thrust for a moment; a Shield swallows one hit.
  A blinking warning in the cockpit tells you when a missile is coming for you. Use it with
  **A**, or press **B** to turn it into energy instead. The AI collects and uses extras too.
  Place pads and choose their extras with the **Pad Tool**.
- 🚦 **Start countdown**: "Ready - Set - Go!" in the game language (German "Achtung - Fertig - Los!",
  French "À vos marques - Prêts - Partez !" ...), big on the HUD and spoken; every bike waits on the grid until "Go"
  and the race clock starts then. Without voice files for a language it beeps instead.
- 🔊 **Sound**: a soundtrack that runs on from the title screen into the race, an engine hum per bike whose pitch
  follows speed and throttle (opponents in 3D, so you hear them coming), and effects for pickups, extras, crashes and
  system failures. Music and effects volume are in the options.
- 🔋 **Bike energy**: crashing into walls or other bikes, or falling off the track and being put back,
  drains the energy bar in the cockpit. At 0 the bike
  suffers a short **system failure**: no thrust for 3 seconds, then it restarts with 30 % energy.
- 🛋️ **VR comfort first**: no forced camera motion, no roll you didn't cause yourself, plus an optional
  speed vignette. Camera shake on hits exists only as an opt-in option for the brave.

## 🛋️ VR comfort

Comfort is a hard rule in this project, not an afterthought:

- The camera is **never** attached to the bike's visual lean. The bike tilts, your view does not.
- No forced camera movement: no automatic rolling, no cutscene camera, and no shake by default.
  Hits are felt through controller vibration and a short red flash at the edge of the view. Weapon hits only cut
  the thrust (the bike slows by its own drag) and make the bike model wobble; your view is never shoved sideways.
  *Options → Camera shake* adds a small, quickly fading shake for players who want it (off by default).
- A speed vignette narrows the view at high speed and can be turned off.
- Thumbstick steering is available for players who prefer not to lean.

## 🎮 Controls

| Action | Meta Quest controllers | Keyboard (desktop testing) | Gamepad |
| --- | --- | --- | --- |
| Accelerate | Right trigger | W / ↑ | Right trigger |
| Brake / airbrake | Left trigger | S / ↓ | Left trigger |
| Steer | Lean body / tilt head, or thumbstick | A / D, ← / → | Left stick |
| Tuck (speed bonus) | Lean head forward | Space | - |
| Use extra | A | E | A |
| Turn extra into energy | B | Q | B |
| Recenter view | Y | C | X |
| Confirm / restart after finish | A | Enter | A |
| Reset onto track | X | R | Y |
| Main menu | Left menu button | Esc | Start |
| Accelerate (bike) | Pedal (optional cadence sensor) | - | - |

> 💡 Sit (or stand) in your normal riding position and press **Y** to recenter before the start.
> Lean steering is measured relative to that position.

## 🚴 Cadence sensor drive (optional)

Turn your stationary bike into a hoverbike. When enabled in the options menu, SHWUP reads your pedalling cadence
over Bluetooth Low Energy and uses it as throttle. The trigger keeps working as well; the stronger signal wins.

- Works with any standard **BLE Cycling Speed and Cadence (CSC)** sensor, for example common crank-mounted
  cadence sensors.
- Thrust starts at **10 rpm** and reaches full power at **75 rpm** by default. Both thresholds can be adjusted
  in the options menu.
- Runs on Quest/Android and on iPhone/iPad (the flat phone version). The Bluetooth permissions are added to the
  Android manifest and the iOS Info.plist automatically; the phone asks once whether SHWUP may use Bluetooth.
- Most sensors accept only one connection at a time, so close other fitness apps first.
- ⚠️ The **VZfit VZ-S sensor kit is not supported**. It only streams data after a licensed handshake through the
  VZfit app, and SHWUP does not work around that licence check.

## 🧰 Requirements

- **Unity 6000.3.29f1** (Unity 6.3 LTS) with the **Android Build Support** module (incl. OpenJDK and Android SDK/NDK);
  for iPhone builds on a Mac also **iOS Build Support** (see [Docs/UnityVersion.md](Docs/UnityVersion.md))
- A **Meta Quest** headset (Quest 2, Quest 3 or Quest Pro) with developer mode enabled
- Packages (installed automatically from `Packages/manifest.json`):
  Universal Render Pipeline, OpenXR, XR Plugin Management, Input System, Splines, Test Framework
- Optional: a BLE cadence sensor and a stationary bike

Performance targets: a stable 72 fps on Quest 2 and 90 fps on Quest 3.

## 🚀 Getting started

1. **Clone** the repository and open the folder with Unity Hub using Unity **6000.3.29f1**.
2. Let Unity import the project and resolve the packages.
3. Use the **HoverRacer** menu in the Unity menu bar to generate the scenes:

   | Menu item | What it does |
   | --- | --- |
   | `HoverRacer → Build Starter Scene` | Builds a playable race scene: track, hoverbike with VR rig, HUD, lighting, post-processing and decoration. |
   | `HoverRacer → Build Menu Scene` | Builds the title screen with the track selection and the options page (laps, language, cadence sensor) and sets it as the first scene of the build. |
   | `HoverRacer → Register Open Scene as Track` | Adds the open race scene to the track selection, with a preview picture taken from the Scene view. |
   | `HoverRacer → Open Content Catalog` | Selects the catalog that lists all tracks and bikes of the selection menu. |
   | `HoverRacer → Add AI Opponents` | Adds three AI bikes to the open race scene. |
   | `HoverRacer → Rebuild Decoration` | Regenerates the neon decoration around the track. |
   | `HoverRacer → Loop Tool` | Opens the loop tool to insert a loop into the selected track. |

4. Press **Play** to test on the desktop (keyboard or gamepad), or use Quest Link for a quick VR test.

> Everything the builders create lands in `Assets/HoverRacer/Generated/`. Don't edit those assets by hand,
> they are overwritten on the next build.

## 📦 Building for Meta Quest

1. Open **File → Build Profiles** and switch the platform to **Android**.
2. Make sure the menu scene is first in the scene list (`Build Menu Scene` does this for you), followed by the race scene.
3. In **Project Settings → XR Plug-in Management**, enable **OpenXR** on the Android tab with the Meta Quest feature group.
4. Connect your Quest via USB, select it as the run device and click **Build And Run**.

## 📱 Phone version (flat, iOS and Android)

The same project also builds a normal-screen version for phones and tablets. Nothing changes for the Quest:
the race scenes stay as they are, and the flat set-up is made in code when a race starts (`Scripts/Flat/`).

- 🎥 **Chase camera** behind the bike (or the cockpit view, switchable in the pause menu).
- 👆 **Controls**: big ◄ ► buttons, brake, extra and *+energy* buttons; gas is automatic (switchable).
- 📲 **Tilt steering**: turn the phone like a steering wheel.
- 🙂 **Head steering**: tilt your head in front of the selfie camera (AR Foundation face tracking: ARKit on
  iPhone XS/XR and newer, ARCore Augmented Faces on Android). The camera only runs while head steering is chosen;
  nothing is shown, recorded or sent. Devices without face tracking fall back to the buttons.
- ⏸️ **Pause menu** (II, top right, or the Android back button): steering mode, *calibrate* (current angle =
  straight ahead), full-lock angle, dead zone, left/right swap, automatic gas, camera view, reset bike, main menu.
  Values are tuned in **Assets → Create → HoverRacer → Flat Profile** (put it in `Resources/`): camera distance,
  field of view, response curve, frame rate, render scale.

**Try it in the editor:** **HoverRacer → Flat Mode → Preview in Editor**, then press Play. The mouse acts as a finger
(tilt and head steering need a real device). Switch the preview off again for VR testing.

**Android (flat APK):** **HoverRacer → Flat Mode → Build Android Flat APK**. The script swaps OpenXR for ARCore,
sets the `HOVER_FLAT` define, the package name `com.Hanjo.SHWUP.flat` (so it installs next to the Quest app),
landscape and OpenGL ES 3, builds to `Builds/Android-Flat/`, and then restores every Quest setting.
Install with `adb install -r Builds/Android-Flat/SHWUP-Flat.apk`. Package name, Apple team and output folder
are in **HoverRacer → Flat Mode → Build Settings**.

**iOS (needs a Mac with Xcode and an Apple developer account):**
1. On the Mac, install Unity Hub with Unity **6000.0.49f1** and the **iOS Build Support** module, and Xcode from the App Store.
   Sign in to Xcode with your Apple ID (**Xcode → Settings → Accounts**).
2. Open the project, then **HoverRacer → Flat Mode → Build Settings**: enter your **bundle id** (it must be unique,
   e.g. `ch.yourname.shwup`) and your **Team ID** (developer.apple.com → Membership).
3. **HoverRacer → Flat Mode → Build iOS Xcode Project**. It ticks *Apple ARKit* and *Face Tracking* under
   **Project Settings → XR Plug-in Management** (iOS tab), sets the camera permission text and exports to `Builds/iOS/`.
   (You can also export on Windows with the iOS module and copy the folder to the Mac.)
4. Open `Builds/iOS/Unity-iPhone.xcodeproj` in Xcode. Under **Signing & Capabilities** tick *Automatically manage signing*
   and pick your team.
5. Connect the iPhone, turn on **Settings → Privacy & Security → Developer Mode** on the phone, pick it as the run
   target and press ▶ (Run). For TestFlight / the App Store: **Product → Archive**.

## 🔊 Sound files

All sounds are set in one asset, **HoverRacer → Sound Profile** (`Assets/HoverRacer/Resources/SoundProfile.asset`):
which clip plays for what, and every pitch, volume and beep interval (engine curve under *Engine Sound*, effects
under *Effects*). Changes there apply to all bikes and also stick when changed in Play mode. An empty clip slot falls
back to the file of that name in a `Resources` folder:

| File | Used for |
| --- | --- |
| `shwup` | Soundtrack of the title screen (fades over to the race track when a race starts) |
| `schwup-track` | Soundtrack during the race (falls back to `shwup` if missing) |
| `engine` | Engine loop of every bike, pitched by speed and throttle; also hums on top while Turbo (high) or Shield (low) runs |
| `beep` | Periodic beeps: Autopilot, quiet missile warning, dimmed low-energy warning (every second by default) |
| `rocket` | Missile launch (falls back to `boom`, pitched up) |
| `boom` | Shockwave, pitched down and muffled |
| `scratch` | Wall collision, louder for harder hits (falls back to `jingle`) |
| `jingle` | Pick up, convert, bike-on-bike crash, shield block and system failure, told apart by pitch |

**Countdown voice:** `Countdown/<language>/ready`, `set` and `go` in a `Resources` folder, e.g.
`Assets/Resources/Countdown/de/go.wav` (language codes `de en fr it es ja zh ko ru`). The lines per language are in
[`Docs/CountdownVoice.md`](Docs/CountdownVoice.md). A language without files beeps (two beeps, a high one for "Go").
Timing (lead-in, seconds between calls) is on the `RaceManager` under *Start countdown*, volumes and beep pitches in
the Sound Profile.

Import settings are set automatically (`Editor/AudioImportRules.cs`): the soundtrack is streamed, the engine and
effects are mono and decompressed for cheap playback on Quest. If the files were imported before, right-click → Reimport.
Any format Unity imports works (`.wav`, `.mp3`, `.ogg`). Missing files only log a warning.

**Music per scene:** every scene has a *Scene Music* object with a `SceneMusic` component. Pick the clip that should
play there (and a volume to even out loud and quiet files); leave it empty to use the Sound Profile's menu or race
music. When the scene changes, the music fades over; the same clip keeps playing without a break.

A single bike can use its own profile via `profileOverride` on its `BikeSfx` / `EngineAudio` (both are added to the
bikes at race start; add them to a bike in the scene yourself to set that).

## 🛤️ Building your own track

1. Select the track object (it has a `TrackGenerator` and a spline).
2. Move, add or remove spline knots in the Scene view. Each knot has a **section** with width, banking,
   arc (0° flat, 180° half-pipe, 360° tube) and wall height.
3. Open `HoverRacer → Loop Tool`, choose the entry knot, adjust radius and offset while watching the preview,
   then click **Insert loop**. `Ctrl+Z` undoes it.
4. The mesh and colliders are regenerated from the spline automatically.
5. Open `HoverRacer → Pad Tool` to place **pickup pads**: click *Add pickup pads to this track*, move the
   preview (or press *Jump to Scene camera*), choose the extra of each pad (or *Random*) and click **Add row**,
   or let *Quick start* spread a few rows over the lap. Random pads get a fixed extra right away; change it later
   in the row list or press *Shuffle*. Rows are stored as positions along the spline, so they move with the track.

To tune the extras, create `Assets → Create → HoverRacer → Item Definition` assets (colour, duration, strength,
energy value, chance for pads without a set extra) and list them under **Items** in the Content Catalog.
With an empty list the built-in Turbo, Shield, Autopilot, Seeker missile and Shockwave are used. If you list your own, add every extra you
want on the pads: a pad whose extra is missing from the list gets a random one.

To race it as an **extra** track next to the starter track:

1. Duplicate `Assets/HoverRacer/Scenes/StarterTrack.unity` (`Ctrl+D`), rename it and open the copy.
2. Reshape the track as above. Then point the Scene view at a nice spot and run `HoverRacer → Register Open Scene as Track`.
   This creates a **Track Definition** in `Assets/HoverRacer/Content/Tracks/`, takes the preview picture,
   adds the scene to the build list and lists it in the catalog.
3. In the Track Definition, set the name, a description and optionally a fixed lap count (0 = use the options setting).
   Run the menu item again any time to take a new preview picture.

## 🏍️ Your own bike

1. **Assets → Create → HoverRacer → Bike Definition** (in `Assets/HoverRacer/Content/Bikes/`).
2. Give it a name, a **model prefab** (facing +Z, origin at the bike's centre; colliders in it are ignored) and/or
   a **Hoverbike Profile** for the handling. Empty fields keep what the race scene has.
3. Drag it into the **Bikes** list of the catalog (`HoverRacer → Open Content Catalog`). The menu shows its model on the turntable.
4. For the **AI opponents**, drag Bike Definitions into the catalog's **Opponent Bikes** list: opponent 1 gets the first entry,
   opponent 2 the second, and so on (the list repeats if it is shorter). An empty list or empty slot keeps the bike built
   into the race scene. The same definition can be in both lists, and it applies to every track, also after rebuilding a scene.

### Preparing a downloaded model for Quest

Models from the internet are often far too heavy for a standalone headset (the whole scene should stay under
150k triangles). `Tools/Blender/prepare_bike.py` joins the meshes, sets scale and orientation, builds three LODs
and exports an FBX that Unity turns into a model with a LODGroup. Keep the originals in `SourceArt/` (outside
`Assets/`, ignored by git) and never in a `Resources` folder: everything in `Resources` ends up in the build.
`Tools/Blender/airbolt.json` holds the settings used for the included Airbolt bike.

In Unity, give each texture an **Android** override with **ASTC** compression (6x6 is a good default) and
use URP/Lit materials with as few textures as possible (pack metallic + smoothness into one texture).

### Paint colours

Bikes whose body material uses the **HoverRacer/Bike Paint** shader can be repainted in any of the 15 colours of the
ZX Spectrum palette: set **Paint Color** (and **Paint Bright**) in the Bike Definition. Several Bike Definitions can share
one model, so the Airbolt comes as red (player default) plus cyan, yellow and magenta variants that the AI opponents use.
For a new model, put the paint areas as neutral grey into the albedo and mark them white in the green channel of the
mask texture (R = metallic, G = paint, A = smoothness).

### Riders

Every Bike Definition can have a **Rider** (a *Rider Definition*, **Assets → Create → HoverRacer → Rider Definition**).
The included **Pilot** (`Assets/HoverRacer/Content/Riders/Pilot/`) rides all Airbolt variants and wears the bike's paint colour
(set *Paint* to *Fixed* or *None* in the Rider Definition to change that).

- **Opponents** sit in a riding pose, keep their hands on the grips and lean into the turns (*Body Lean Angle*).
- **You** get a full body as well: the spine bends to follow your head when you lean or tuck, the hands stay on the grips
  (two-bone inverse kinematics adjusts the arms) and the head is hidden so it never blocks your view. Since you steer by
  leaning, the controllers are not used; tick *Hands Follow Controllers* in the Rider Definition to let the arms follow
  them instead. *Options → My body* switches the body off (an empty seat, as before).
- In the Bike Definition, *Rider Offset* moves the rider on the seat and *Left/Right Grip* set where the wrists go,
  so the same rider fits other bikes.
- Tuning for VR (optionally moving the camera into the rider's eyes, maximum spine bend, and for controller hands the wrist offset and hand angle)
  is in the Rider Definition.

To make a new rider from a rigged character, use `Tools/Blender/prepare_rider.py` (settings for the Pilot in
`Tools/Blender/pilot.json`): it bakes the riding pose into the model, merges the flat-colour materials into one tiny
palette texture with a paint mask (one draw call, recolourable with the *Bike Paint* shader), keeps the head as a separate
mesh and builds three LODs (about 7.8k, 2.7k and 0.9k triangles).

> After updating, run `HoverRacer → Build Menu Scene` once so the options page gets the *My body* button.

The order of the catalog lists is the order in the menu. The catalog and definitions are yours: the builders only
create them when they are missing and never overwrite them.

## 🗂️ Project structure

```
Assets/HoverRacer/
  Scripts/Bike/          Hoverbike physics, tuning profile and player input (lean + controller)
  Scripts/XR/            Head tracking and recentering
  Scripts/Track/         Spline-to-mesh track generator and loop math
  Scripts/Race/          Race manager, lap counting, positions, race settings
  Scripts/Content/       Track/Bike Definitions, content catalog, saved track/bike choice
  Scripts/AI/            AI opponents
  Scripts/UI/            Cockpit HUD and result screen
  Scripts/Menu/          Title and options menu, VR laser pointer, mouse pointer
  Scripts/Sensors/       Bluetooth cadence sensor
  Scripts/Localization/  String table and language switching (9 languages)
  Scripts/Energy/        Bike energy, collision damage, system failure, hit feedback
  Scripts/Items/         Extras (Item Definitions, slot, Turbo, Shield) and pickup pads
  Scripts/Comfort/       Speed vignette, comfort settings (camera shake)
  Scripts/Flat/          Phone version: chase camera, on-screen controls, tilt and head (selfie camera) steering
  Editor/                Scene builders, Loop Tool, Pad Tool, AI opponent builder, Android manifest setup, flat phone builds
  Tests/Editor/          EditMode tests
  Content/               Your Track and Bike Definitions (+ track preview pictures)
  Resources/             ContentCatalog: which tracks and bikes the menu offers
  Generated/             Builder output (do not edit by hand)
Assets/Plugins/Android/  CadenceBle.java, the BLE client for the CSC profile
```

## 🧪 Tests

Pure logic (loop math, lap counting and positions, AI math, cadence parsing, flat steering math, localization completeness) is covered
by EditMode tests. Run them via **Window → General → Test Runner → EditMode → Run All**.

## 🌍 Adding a language or text

All in-game texts live in `StringTable` and are shown via `Localization.Get` or the `LocalizedText` component.
Never hard-code UI strings. Every new row needs all nine language columns; an EditMode test fails if one is missing.

---

<div align="center">

Made with 💜 and a lot of neon.

</div>

## 🙏 Credits

- **Airbolt** bike model: based on ["Hoverbike2" by **shiimosa**](https://sketchfab.com/3d-models/hoverbike2-0ea5bbf67cd44fce8f4c932d5795a500), licensed under
  [Creative Commons Attribution 4.0](http://creativecommons.org/licenses/by/4.0/). Changes: polygon count reduced,
  LODs added, rescaled and reoriented, textures repacked and the paint made recolourable.
- **Pilot** rider: based on the "Swat" character from the [Ultimate Animated Character Pack by **Quaternius**](https://quaternius.com),
  released under [CC0 1.0 (public domain)](https://creativecommons.org/publicdomain/zero/1.0/). Changes: riding pose,
  meshes merged, palette texture with a paint mask, LODs added, weapon and animations removed.
- **Music and sounds** (all files in `Assets/Resources`): created by **Hanjo** with
  [ACE-Step 1.5](https://github.com/ace-step/ACE-Step) in ComfyUI. Countdown voice: **Hanjo**'s own voice.
- **Font** "Anton" by **Vernon Adams** and the Anton Project Authors, licensed under the
  [SIL Open Font License 1.1](https://openfontlicense.org) (licence text in `Assets/HoverRacer/Resources/Fonts/Anton-OFL.txt`).
- **HUD symbols** (speedometer, bolt, clock, crown): drawn by **Hanjo**.
