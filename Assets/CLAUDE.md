# HoverRacer – Projektregeln für den KI-Agenten

## Worum es geht
Futuristisches VR-Rennspiel mit **Hoverbikes**, inspiriert von WipEout (Tempo, Neon, Antigrav-Strecken)
und V-Racer Hoverbikes (**Neigungssteuerung**: Lenken durch Oberkörper-/Kopfneigung).
Hobby- und Lernprojekt: Der Entwickler hat Grundkenntnisse in Unity und will verstehen, was passiert.
Der Agent baut das technische Fundament, der Mensch gestaltet Strecken, Fahrzeuge und das Fahrgefühl.

## Arbeitsweise
- **Kleine, prüfbare Schritte.** Pro Auftrag ein Feature, danach kurz erklären, was sich geändert hat und warum.
- **Lernen hat Vorrang:** Neue Konzepte (PID, Quaternions, Splines …) in 2–3 Sätzen erklären, Code verständlich kommentieren (Kommentare und Bezeichner auf Englisch).
- Vor grösseren Umbauten kurz den Plan nennen und auf ein Okay warten.
- Spielgefühl kann der Agent nicht beurteilen – Tuning-Werte immer in `HoverbikeProfile`, im Inspector oder in ScriptableObjects einstellbar machen, nie hart codieren.
- Nach Änderungen: Kompilierfehler prüfen (Unity-Konsole bzw. `Editor.log`). Für reine Logik bevorzugt EditMode-Tests unter `Assets/HoverRacer/Tests`.
- Git: ein Commit pro abgeschlossenem Schritt, klare Commit-Nachricht.

## Technik
- **Unity 6 (6000.x LTS)**, URP, OpenXR (Quest + PCVR aus einem Projekt), Splines-Paket.
- Unity-6-APIs verwenden: `rb.linearVelocity` (nicht `velocity`), `linearDamping`, `PhysicsMaterial`, `FindFirstObjectByType`.
- Eingabe: `UnityEngine.XR.InputDevices` für Headset/Controller, Input System (`ENABLE_INPUT_SYSTEM`) für Tastatur/Gamepad.
- Namespace `HoverRacer`, Editor-Code in `HoverRacer.EditorTools`.
- Sprache: Editor-Texte (Tooltips, Menüs, Inspector) auf Englisch. Texte im Spiel nie hart codieren, sondern als Schlüssel in `StringTable` (alle Sprachen: de, en, fr, it, es, ja, zh, ko, ru) und per `Localization.Get` / `LocalizedText` anzeigen.
- Menüs in VR: World-Space-Canvas, Klick per `MenuButton` (BoxCollider + Physik-Ray), kein EventSystem.
- Physik: 90 Hz Fixed Timestep (wird vom `RaceManager` gesetzt). Physik in `FixedUpdate`, Optik in `Update`.

## Struktur
```
Assets/HoverRacer/
  Scripts/Bike/     HoverbikeController (Physik), HoverbikeProfile (Werte), BikeControls (Basis: Steer/Throttle/Brake/Tuck),
                    BikeInput (Spieler: Neigung + Controller), BikeLights (je 2 Scheinwerfer-Spots + rote Rücklichter an den Lampen des Modells, BikeDefinition.lamps; an/aus in Optionen > Allgemein (LightSettings, Standard: flach an, VR aus), Farben/Helligkeit im RaceProfile "Bike lights"), LeanSettings (Spieler-Einstellungen der Neigungssteuerung in Optionen > Steuerung: Lenkmodus, voller Einschlag bei X cm Lehnen und Y° Kopfkippen – addieren sich, 0 = aus –, Totzone; Standard = umgerechnete Szenenwerte)
  Scripts/XR/       HeadPoseTracker (Kopf → Kamera, Zentrieren)
  Scripts/Track/    TrackGenerator (Spline → Mesh + Collider, Sections pro Knoten; Section.gap = Sprunglücke bis zum nächsten Knoten, Respawn landet per SafeRespawnT hinter der Lücke), LoopShape (Looping-Mathematik),
                    TrackJson (Strecke als JSON: Knoten, Sections, Pads, Start; Hash = Fingerabdruck der Fahrbahn),
                    StartFinishGate (setzt ein Tor-Modell auf die Rundenlinie t = 0 und legt eine Karolinie über die Fahrbahn),
                    ToriiRow (Reihe einfacher Neon-Torii über der Strecke, Fushimi-Inari-Stil, ersetzt die Pylonen)
  Scripts/Race/     RaceProfile (alle Renn-Regeln und -Werte: Startaufstellung, Intro, Countdown, Ziel, Energie, Respawn …; zentral Resources/RaceProfile, Menü "HoverRacer/Race Profile", pro Strecke übersteuerbar per TrackDefinition.raceOverride, Menü "HoverRacer/Race Profile Override for Open Track"; im RaceManager bleiben nur Szenen-Referenzen, startT und lapsOverride),
                    RaceManager (Startaufstellung vor der Rundenlinie, Start-Countdown "Achtung – Fertig – Los" (RaceCountdown, testbar; Bikes warten per BikeControls.HeldAtStart bis "Los", Rennuhr startet dann), Runden, Zeiten, Platzierung, Respawn, Events LapStarted/LapCompleted; nach der letzten Runde: Ehrenrunde des Siegers, dann sanft anhalten), LapTracker (Rundenzählung + Platzierung, testbar),
                    IntroFlyover (nur Desktop/Handy, nie VR: vor dem Countdown Flug von hoch über der Strecke zur Spielerkamera mit Streckennamen; verschiebt die Kamera nur während des Renderns, Werte im RaceProfile),
                    HonourLapCamera (nur Desktop/Handy, nie VR: nach dem Ziel (Sieg-Ehrenrunde, optional auch andere Plätze: orbitForEveryPlace) kreist eine eigene Kamera um das Spieler-Bike, Ehrenrunde und danach; Kugel-Cast vom Bike aus holt sie vor Wänden/Strecke näher, Bikes ignoriert; Spielerkamera wird nur abgeschaltet; Desktop-Ergebnistafel fährt an ihr mit; Werte im RaceProfile "Honour lap camera", Mathe in HonourLapOrbitMath testbar),
                    SlopeLook (nur Desktop/Handy, nie VR: liest die Strecke vor dem Spieler-Bike; biegt sie nach oben (Steigung, Looping), schaut die Kamera etwas hoch und der Bildwinkel wird weiter, über Kuppen optional nach unten; Werte im RaceProfile "Slope look", getrennt für Cockpit und Verfolgerkamera; BikeInput, FlatCameraFit und FlatChaseCamera lesen die Winkel, Mathe in SlopeLookMath testbar),
                    GhostRace (nimmt jede Runde auf, zeigt die beste Runde als durchsichtiges Bike), GhostData (Aufnahme + Binärformat, testbar),
                    GhostStore (Ghost pro Strecke in persistentDataPath/Ghosts),
                    TestDriveMode (Probefahrt aus Optionen > Steuerung: Starter-Szene ohne Gegner, Pads, Energie, Extras, Countdown und Ziel; zurück ins Menü auf den Steuerung-Tab),
                    TestDriveOverlay (Steuerung-Optionen während der Probefahrt, Renn-HUD und Extra-Knöpfe ausgeblendet: VR als Tafel am CameraRig unten vorne mit Controller-Lasern, Handy mittig unter dem Pause-Knopf; Handy kalibriert beim Start und nach jeder Änderung)
  Scripts/AI/       AIDriver (KI-Gegner: folgt dem Spline, bremst vor Kurven, weicht aus), AIDriverMath (testbare Fahrmathematik)
  Scripts/UI/       BikeHUD (Renn-HUD in BikeHUD.Screen.cs, Countdown-Anzeige in BikeHUD.Countdown.cs: Desktop/Quest nach hud.png – Desktop als Overlay, VR als Tafel fest vor dem Bike; Handy eigenes Layout um die Knöpfe, hoch und quer; Balken rot→grün hinter Tempo/Energie; HUD-Symbole in Resources/ItemIcons, Zeichen-Skript Tools/Icons/HudSymbols),
                    GameFont (die eine Schrift des Spiels: Resources/Fonts/Anton-Regular, ersetzt beim Laden die Unity-Standardschrift in allen Szenen; Japanisch/Chinesisch/Koreanisch aus mitgelieferten Noto-Teilmengen HoverRacerCJK-JP/SC/KR, Kyrillisch aus Oswald (HoverRacerCyrillic) als Fallback, CJK-Schrift der aktiven Sprache zuerst – nötig für WebGL, das keine OS-Schriften sieht. Neue russische/CJK-Texte in der StringTable: Tools/Fonts/build_fallback_fonts.py neu laufen lassen, der EditMode-Test meldet fehlende Zeichen)
                    RaceResultScreen (Bravo/Pfui-Tafel nach dem Ziel, zur Laufzeit gebaut: Freischalt-Zeile, Knöpfe NOCHMAL/STRECKENWAHL/NÄCHSTE STRECKE (nur wenn das nächste Rennen offen ist; nach einem Pokal öffnet das Menü auf dem nächsten Rennen, RaceSelection.SetPending/ApplyPending), A/B bzw. Enter/Esc),
                    ResultTrophy + TrophyMesh (drehender 3D-Pokal Gold/Silber/Bronze, Mesh im Code gedrechselt; alle Werte in TrophyProfile = Resources/TrophyProfile, Menü "HoverRacer/Trophy Profile", wirken live),
                    DrawOnTop (nur ohne Headset: Ergebnis-Tafel + Pokal auf Layer 31 "Draw On Top", eine URP-Overlay-Kamera unter der Hauptkamera zeichnet sie über die Welt – Banden schneiden nicht mehr hinein)
  Scripts/Sensors/  CadenceSensor (Bluetooth-Trittfrequenzsensor als Gas, Quest/Android + iOS), CadenceBle (Plattform-Plugin dahinter), CadenceMath (CSC-Paket → U/min)
  Plugins/Android/  (unter Assets/) CadenceBle.java – BLE-Client für das Cycling-Speed-and-Cadence-Profil
  Plugins/WebGL/    (unter Assets/HoverRacer/) HoverWebInput.jslib – Touch-Erkennung, Neigungssensor (deviceorientation) und Bildschirmwinkel für FlatWebInput
  Plugins/iOS/      (unter Assets/) CadenceBle.mm – dasselbe für iOS (CoreBluetooth); Editor/IosBluetoothPlist setzt Bluetooth-Text + Framework im Xcode-Projekt
  Scripts/Content/  TrackDefinition, BikeDefinition (ScriptableObjects), ContentCatalog (Resources/ContentCatalog.asset: Strecken, Spieler-Bikes, Gegner-Bikes, Ligen, unlockPlace), RaceSelection (gewählte Liga/Strecke/Bike, PlayerPrefs),
                    LeagueDefinition (Liga = KI-Schwierigkeit + Geschwindigkeitsklasse aller Bikes; skaliert die KI-Werte der Szene; ohne Liste im Katalog eingebaut: Funken/Blitz/Nova, Icons Resources/ItemIcons/League_<id>),
                    LeagueProgress (Freischaltung pro Liga in PlayerPrefs; LeagueRules testbar: Platz ≤ unlockPlace öffnet die nächste Strecke, alle Strecken = nächste Liga)
  Scripts/Rider/    RiderDefinition (ScriptableObject: Modell, Knochennamen, VR-Tuning), RiderRig (Pose: Gegner lehnen sich, Spieler: Oberkörper folgt dem Kopf, Hände am Lenker, Kopf versteckt; optional Arme an den Controllern),
                    TwoBoneIK (testbare IK-Mathematik), RiderSettings ("Mein Körper" an/aus, PlayerPrefs)
  Scripts/Menu/     MainMenu (Titel + Liga-/Streckenauswahl mit Pokal-Abzeichen und Bestwerten, Seiten blenden ein), TrackHologram (drehendes Neon-Modell der gewählten Strecke links der Tafel, blendet über; Form aus TrackDefinition.layout; von Hand drehbar: seitlich ziehen = drehen, hoch/runter = um die x-Achse kippen; Finger/Maus oder VR-Laser mit Trigger/Grip, Schwung läuft aus, dann wieder Auto-Drehung), OptionsMenu (die eine Optionsseite mit Tabs, zur Laufzeit gebaut: im VR-Menü auf dem World-Space-Canvas,
                    auf dem Handy als Bildschirm-Overlay – gleich im Hauptmenü und im Pause-Menü), MenuButton, MenuPointer (VR-Laser), DesktopMenuPointer (Maus/Touch); MenuPointerBase: Knöpfe haben Vorrang, ein Druck daneben greift ein Menü-Modell;
                    MenuSpinner (gemeinsame Basis für Auto-Drehung + Drehen/Kippen von Hand mit Schwung), Turntable (Bike im Titelmenü, dreht um die Modellmitte, kippt nach dem Loslassen wieder aufrecht)
  Scripts/Localization/ Localization (aktive Sprache, PlayerPrefs), StringTable (alle Spieltexte DE/EN), LocalizedText
  Scripts/Energy/   EnergyState (testbare Energieregeln), BikeEnergy (Energie pro Bike, Kollisionsschaden, Systemausfall bei 0),
                    HitFeedback (Spieler: Vibration, rotes Aufblitzen, optional Kamera-Wackeln) – vom RaceManager zur Laufzeit angehängt
  Scripts/Items/    ItemDefinition (ScriptableObject pro Extra, ohne Liste im ContentCatalog eingebaute Defaults), ItemMath (testbar: gewichteter Zufall),
                    ItemHolder (Slot + aktive Effekte Turbo/Schild/Autopilot, A/B), AutopilotDriver (übernimmt das Spieler-Bike mit AIDriverMath, sanfte Übergabe),
                    SeekerMissile (folgt dem Spline zum nächsten Bike vor dir innerhalb der Zielreichweite `range`, nur auf dem letzten geraden Stück direkt; ohne Ziel fliegt sie der Strecke nach ins Leere; ItemHolder.LockTarget + Lock-Ring im HUD), ShockwaveFx (Treffer im Radius + Ring), PickupPadTrack (Pad-Reihen als Spline-t mit festem Extra pro Pad, baut Pads zur Laufzeit in der Farbe des Extras), PickupPad
  Scripts/Audio/    GameAudio (Clips per Dateiname aus Resources, Effekt-Pool 2D/3D), MusicPlayer (Soundtrack, szenenübergreifend, blendet über), SceneMusic (Musik pro Szene),
                    SoundProfile (zentrales Asset Resources/SoundProfile: Clips + alle Sound-Werte), BeepPulse (periodische Beeps),
                    EngineAudio (Motor-Loop pro Bike, Pitch nach Tempo), BikeSfx (Effekte aus Energie-/Extra-Events), SoundSettings (Lautstärken, PlayerPrefs),
                    CountdownVoice (Countdown-Rufe pro Sprache aus Resources/Countdown/<de|en|…>/ready|set|go, sonst Piepen; Texte in Docs/CountdownVoice.md),
                    AnnouncerVoice (Ansager: Streckenname in der Streckenwahl und beim Rennstart, Bravo/Pfui auf der Ergebnistafel; Resources/Announcer/<Sprache>/<Zeile>.wav, Zeile = Mitte des nameKey (track.sunset.name → sunset), fehlt = still; schneiden mit Tools/Audio/split_announcer.py)
  Scripts/Comfort/  SpeedVignette (Komfort, Treffer-Aufblitzen), ComfortSettings (Kamera-Wackeln an/aus, PlayerPrefs)
  Scripts/Flat/     Handy-Version (iOS / Android "flat", kein VR): FlatMode (aktiv bei iOS, Define HOVER_FLAT, Editor-Vorschau oder WebGL im Handy-/Tablet-Browser),
                    FlatWebInput (WebGL: Touch-Gerät erkennen, Handy-Neigung und Bildschirmdrehung aus dem Browser; Browser-Seite in Plugins/WebGL/HoverWebInput.jslib, iPhone fragt nach einem Tipp um Erlaubnis, braucht https),
                    FlatRaceRig (baut beim Rennstart per Code um: Verfolgerkamera, HUD auf den Bildschirm), FlatChaseCamera,
                    FlatControls (virtueller Analog-Stick + Gas/Bremse, spiegelbar; Pause-Menü öffnet die OptionsMenu-Seite; BikeInput liest daraus), FlatSettings (PlayerPrefs),
                    FlatProfile (Resources/FlatProfile: Kamera-/Lenkwerte), FlatSteeringMath (testbar), FaceTiltTracker (Kopfneigung per Selfie-Kamera, AR Foundation),
                    FlatMenuStage (Menü-Bühne: Hochformat Tafel unten / Bike bzw. Strecke oben, Querformat Bühne links; bewegt die Kamera, nie die Tafel)
  Scripts/Online/   Online-Rennen (Docs/Online.md): OnlineSession (Sitzung über Szenenwechsel: Lobby-Aktionen, Runden starten/beitreten, "Los!"-Zeit; jeder schreibt nur seinen PlayerRecord),
                    OnlineLobbyRules (testbar: neueste Einstellung gewinnt, Änderung hebt BEREIT auf, alle bereit, Rennstarter, alle geladen), OnlineRace (ist dieses Rennen online?),
                    OnlineRaceSync (im Rennen: warten bis alle geladen, Countdown auf gemeinsames "Los!", eigenes Bike senden, Letzter nach 2 s im Ziel, Abbruch), OnlineGridPanel (Tafel "Warte auf alle Fahrer" / Meldungen),
                    RemoteBikeDriver (fremdes Bike = Gegner-Bike ohne KI und ohne Physik, HoverbikeController.BecomePuppet), NameTag (Name über fremden Bikes), SnapshotBuffer (Glättung, testbar),
                    IOnlineTransport (einzige Schnittstelle zum Netzwerkdienst); Fusion/ FusionTransport + FusionBikeState (Photon Fusion 2 Shared Mode, nur mit Define HOVER_FUSION).
                    Menü-Seite dazu: Scripts/Menu/OnlineLobbyPage (Kopie der Streckenseite zur Laufzeit), NameEntryPage (Spielername mit eigener Tastatur, PlayerName in PlayerPrefs), MenuClone (Knöpfe kopieren).
                    Ohne Fusion-SDK wird nichts davon aktiv (ONLINE-Knopf fehlt); Werte im RaceProfile "Online race"
  Editor/           FusionSetup (setzt HOVER_FUSION, wenn das Fusion-SDK importiert ist, und baut Resources/Online/FusionBikeState.prefab; "HoverRacer/Online/Rebuild Network Prefab"),
                    StarterSceneBuilder ("HoverRacer/Build Starter Scene"), MenuSceneBuilder ("HoverRacer/Build Menu Scene"),
                    LoopTool ("HoverRacer/Loop Tool"), PadTool ("HoverRacer/Pad Tool"), AIOpponentBuilder ("HoverRacer/Add AI Opponents"),
                    ContentTools ("HoverRacer/Register Open Scene as Track", "HoverRacer/Open Content Catalog"),
                    ProgressMenu ("HoverRacer/Progress/...": Liga-Fortschritt zurücksetzen / alles freischalten), LeagueAssetsMenu (Funke/Blitz/Nova als bearbeitbare Assets in Content/Leagues + Katalog),
                    TrophyProfileMenu ("HoverRacer/Trophy Profile": legt die Pokal-Werte als Asset an bzw. öffnet sie),
                    TrackModelBaker ("HoverRacer/Bake Track Models for Menu": liest den Spline jeder Katalog-Strecke in TrackDefinition.layout; nach Spline-Änderungen neu ausführen),
                    AudioImportRules (Importeinstellungen der Sound-Files), SoundProfileMenu (HoverRacer > Sound Profile),
                    TrackJsonTools ("HoverRacer/Track JSON": Export/Import), StartGateBuilder ("HoverRacer/Start Gate", "HoverRacer/Torii Gates", "HoverRacer/Ghost")
                    AppIconSetup ("HoverRacer/App Icons/Apply To Player Settings": setzt die Icons aus Icons/ für Standard, iOS und Android inkl. adaptiv)
                    IconShotRenderer + AppIconComposer ("HoverRacer/App Icons/Render Shots", "Build Icons From Render"): rendert Bike + Fahrer scharf in einer Vorschau-Szene
                    (Werte in Icons/IconShotSettings.asset: Pose, Kamera, Licht, Grössen; transparent per Schwarz/Weiss-Doppelrendering) nach StoreArt/Renders und baut daraus alle App-Icons
                    MobileFlatBuild ("HoverRacer/Flat Mode/...": Editor-Vorschau, Android-Flat-APK, iOS-Xcode-Projekt; stellt Quest-Einstellungen danach wieder her)
                    TrackPresetBuilder ("HoverRacer/New Tracks": baut die Strecken aus TrackPresets – Sunset Lagoon / Desert Mirage / Dune Hopper leicht, Aurora Canyon / Neon Skyline / Rooftop Run mittel, Magma Core / Glacier Knot / Canyon Leap schwer; die letzten drei mit Sprüngen (PresetKnot.Pitch für Absprung/Landung, .Gap für die Lücke) –
                    als Kopie der Starter-Szene mit eigenem Spline, Sections, Pads, Looping, Himmel (TrackSky malt Sky.png), Deko aus Grundformen (TrackScenery),
                    Katalogeintrag, Vorschaubild und JSON; "Rebuild Scenery of Open Track" setzt die Deko nach Spline-Änderungen neu, "Rebuild Scenery of All Preset Tracks" dasselbe für alle Preset-Szenen samt Menü-Modell und JSON, "Retake Preview of Open Track" das Vorschaubild)
  Icons/            App-Icons (1024er Master, Android adaptiv Vorder-/Hintergrund, rund) – erzeugt per "Build Icons From Render" (erste Version aus einem Screenshot mit Tools/Icons/make_icons.py), Quest-Store-Bilder liegen in StoreArt/Quest (ausserhalb von Assets)
  Content/Gates/    Start-Tor-Prefab (Cyberpunk-Torii) + Materialien – vom Builder nur angelegt, wenn sie fehlen ("Rebuild Gate Prefab" überschreibt)
  Content/Tracks/   auch <id>.track.json (Export der Strecken); <Szene>/ = Materialien + Sky.png/Sky.mat einer Preset-Strecke (nur angelegt, wenn sie fehlen)
  Content/Riders/<Name>/ Fahrer-Modell (FBX, Ruhepose = Sitzpose, _Body/_Head mit _LOD0.._LOD2), Palettentextur + Lackmaske, Rider Definition
  Content/Bikes/<Name>/  Bike-Modell (FBX mit _LOD0.._LOD2), Texturen (Android: ASTC), Materialien, Bike Definitions (eine pro Lackfarbe)
  Shaders/          BikePaint (URP-Lit-Variante: Lackflächen per Maske in ZX-Spectrum-Farbe, Farbe aus der Bike Definition; Keyword _DITHER_FADE + _Fade = Einblenden per Dither, nur für den Fahrer in der HonourLapCamera)
  Content/          Track-/Bike-Definitionen des Entwicklers – Builder legen sie nur an, wenn sie fehlen, nie überschreiben
  Resources/        ContentCatalog (Liste der wählbaren Strecken und Bikes)
  Tests/Editor/     EditMode-Tests (Test Runner)
  Generated/        vom Builder erzeugte Assets – nicht von Hand bearbeiten, wird überschrieben
  Scenes/
```

## Nicht verhandelbar: VR-Komfort und Performance
- Die Kamera ist **nie** an der optischen Schräglage des Bikes befestigt (`Visual` neigt sich, `CameraRig` nicht).
- Keine erzwungenen Kamerabewegungen (kein Kamera-Shake, kein Rollen ohne Kopfbewegung des Spielers).
  Einzige Ausnahme: die Option „Kamera-Wackeln“ (`ComfortSettings.CameraShake`, Standard **aus**) – nur Verschiebung des CameraRig um wenige cm, nie Rotation.
  Treffer sonst über Controller-Vibration, Vignette-Aufblitzen und Sound spürbar machen. Waffen bremsen nur über Schubausfall
  (`HoverbikeController.CutThrust`), wackeln lässt nur das Modell (`visual`); das Spieler-Bike wird nie seitlich weggestossen.
- Ziel: stabile 72 fps auf Quest 2, 90 fps auf Quest 3/PCVR. Budget Quest: < 150k Dreiecke sichtbar, < 100 Draw Calls, keine Echtzeitschatten, Post-Processing sparsam.
- Komfortoptionen (Vignette, Lenkmodus Stick statt Neigung) müssen abschaltbar bleiben.
- Die Handy-Version (`FlatMode.IsActive`) darf den Quest-Build nie verändern: Szenen bleiben VR-Szenen, umgebaut wird nur zur Laufzeit.
  Die Verfolgerkamera folgt dem Bike-Körper (nie `Visual`) und ist nur im Flat-Modus erlaubt.

## Begriffe
- **Neigung/Lean**: seitlicher Kopfversatz + Kopfkippen relativ zur zentrierten Haltung → `BikeInput.Steer`.
- **Ducken/Tuck**: Kopf nach vorne → kleiner Tempobonus.
- **Section**: Streckeneinstellung pro Spline-Knoten (Breite, Neigung/Banking, Wölbung/Arc, Bandenhöhe).
- **Arc**: 0° flach, 180° Halfpipe, 360° Röhre.

## Assets für Quest
- Fahrer mit `Tools/Blender/prepare_rider.py` aufbereiten (Sitzpose als Ruhepose, ein Material, Kopf als eigenes Mesh). Budget: LOD0 höchstens ca. 8k Dreiecke, 1 Material.
- Fremde Modelle zuerst mit `Tools/Blender/prepare_bike.py` aufbereiten (Meshes zusammenfassen, Massstab, +Z vorne, LODs). Originale in `SourceArt/` (ausserhalb von Assets, von git ignoriert), nie in einen `Resources`-Ordner.
- Bike-Budget: LOD0 höchstens ca. 25k Dreiecke, höchstens 3 Materialien, Texturen max. 2048 (Masken/Normal 1024 auf Android).
- Fremde Assets nur mit kommerziell nutzbarer Lizenz (z. B. CC BY, nicht CC BY-NC) und mit Eintrag unter "Credits" im README.
