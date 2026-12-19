# Online race (prototype)

Real-time races against other players on Quest, phones, desktop and WebGL, on **Photon Fusion 2 in Shared Mode**.
No server of our own: Photon's cloud relays the messages (free up to 100 players online at the same time).

The prototype is deliberately small: other players instead of the AI opponents, **no extras, no AI, no ghost**.
Energy, respawn, laps, positions, countdown and the result screen work as usual.

## Setup (once per machine)

1. **App ID**: sign in at the Photon dashboard (dashboard.photonengine.com), *Create a new app*,
   type **Fusion**, SDK version **Fusion 2**. Copy the App ID.
2. **SDK**: download the Fusion 2 SDK (`.unitypackage`) from the Photon website and import it into the project
   (Assets > Import Package > Custom Package). Fusion opens the *Fusion Hub*: paste the App ID there
   (it is stored in `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`).
3. Wait for the recompile. `FusionSetup` (editor script) notices Fusion, adds the scripting define
   `HOVER_FUSION` for Android, iOS, Standalone and WebGL, recompiles once more and creates the network prefab
   `Assets/HoverRacer/Resources/Online/FusionBikeState.prefab`. The console says what it did.
   If the prefab is ever missing: **HoverRacer > Online > Rebuild Network Prefab**.
4. Repeat steps 2-3 on every machine (Mac and Windows PC), with the **same SDK version and App ID**.
   `Assets/Photon/` and the prefab are **not committed** (`.gitignore`): the repository is public, Photon's SDK is not open source
   (no redistribution in a public repo), and a public App ID could be used by others against our free 100 players.

Without the SDK nothing changes: the online code is not compiled and the ONLINE button is hidden.

## Playing

Track page in the menu: **ONLINE** next to GO. Everybody who picks the same **track and league** and presses ONLINE
lands in the same race (Fusion joins an open session or opens a new one).

- While waiting, a panel in front of the bike (on phones: on the screen) lists the players in grid order, shows the
  seconds until the automatic start and, from two players on, a **START** button (VR: laser + trigger, desktop: mouse
  or A / Enter, phones: tap). Any player may press it.
- **Laps**: everybody races the host's laps (it starts with its own setting; the host gets -/+ buttons in the waiting
  room, the others see the number). Each player's own lap option does not count online.
- The first player in the session is the *host*. It waits up to *Online Wait Seconds* (Race Profile, default 20 s),
  until *Online Max Players* are there, or until someone presses START, then sets "Go!" *Online Start Delay* seconds ahead. Every device starts its
  countdown so that "Go!" falls on the same moment; the session then closes for newcomers.
- Alone after the wait time? The race starts anyway (handy for testing with one device).
- No connection (wrong App ID, offline): "No connection - you race alone".
- **Race again** on the result screen = a new online race on the same track. GO in the menu = normal race again.

To test on one computer: build a desktop player and run it next to the editor (both press ONLINE on the same track).

## How it works

- Every device drives its **own** bike with the normal physics and sends position, rotation, speed, steering and
  race progress about 30 times per second (`OnlineRaceSync`). Nobody waits for the network to steer - important in VR.
- The other players are the scene's opponent bikes with the AI removed (`RaceManager.TakeRemoteBike`), moved by
  `RemoteBikeDriver` without physics (`HoverbikeController.BecomePuppet`). They are shown *Online Interpolation Delay*
  (0.15 s) in the past and blended along a curve (`SnapshotBuffer`), so they glide instead of jumping.
- By default you drive through the others (*Online Bike Collisions* off): over the network a bump could only push you.
- The scene needs **max players - 1** opponent bikes (the preset tracks have them).

### Changing the network service later

Only two files know Photon: `Scripts/Online/Fusion/FusionTransport.cs` and `FusionBikeState.cs`.
Everything else talks to `IOnlineTransport`. A move to Unity Netcode + Relay (or anything else) means one new class
that implements this interface, plus a line in `OnlineTransport.Create()`.

## Known limits of the prototype

- Finish order is the order in which each device *sees* the others cross the line: in a photo finish two devices may
  disagree by one place.
- A player who joins exactly while "Go!" is being set can end up on the same grid slot as another (drive-through
  bikes, so it only looks odd).
- No names above the bikes yet, no lobby screen, no extras.
