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

**Name**: on the very first start the game asks for the player's name (own on-screen keyboard: VR lasers, mouse or
touch; a real keyboard works too). Changeable in Options > General > NAME. Letters A-Z, digits, space, `-`, `_`,
at most 12. The others see it in the lobby and above your bike.

**ONLINE** on the title page (only when the SDK is imported) connects and opens the **lobby** - a copy of the track
page. Online there are no leagues: all tracks are open, nothing is unlocked, no trophies.

- In the picture frame: every player with their bike and state (READY / CHOOSING... / RACING / AT THE RESULTS).
- **Everybody** may change the track (arrows) and the laps (-/+). The newest change wins and **takes back every
  READY**, so nobody starts on a track they did not agree to. The bike is your own business (no reset).
- **READY** (press again: NOT YET). When everybody in the session is ready (at least 2), the race starts by itself:
  every player loads the track; on the grid a panel shows who is still loading. "Go!" comes *Online Start Delay*
  seconds after the last one has loaded (or after *Online Wait Seconds*, so a crashed device can't block it).
- Somebody still looking at the results blocks the next start until they come back to the lobby or leave.
- Result screen: **LOBBY** = back to the same players (choose the next race together), **LEAVE** = out of the
  session, to the title page. In the race, Esc / the pause menu's LOBBY also go back to the lobby.
- Everybody else left during the race: "Race cancelled", back to the lobby. Connection lost: back to the title page.
- 2 s after the second-last player finished, the last one's race ends too (*Online Last Place Delay*).

To test on one computer: build a desktop player and run it next to the editor (both press ONLINE, then READY).

## How it works

- **Session and lobby** (`OnlineSession`, lives across scene changes): every player writes only their own
  `PlayerRecord` (name, bike, phase, settings change with time stamp, READY for which stamp, round, loaded, "Go!").
  `OnlineLobbyRules` turns all records into one picture that comes out the same on every device (newest settings,
  who is ready, the round's race starter, "Go!" time) - no messages, no single owner. The session host (Fusion's
  master client; a new one takes over when it leaves) only says "round N starts" when everybody is ready.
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
- Pausing on a phone stops only your own bike (the others race on).
- No extras, no AI fill-up, no ghosts online.
