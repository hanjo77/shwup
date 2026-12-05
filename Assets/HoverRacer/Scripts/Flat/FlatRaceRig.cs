using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Turns the VR set-up of a race scene into the flat (phone) set-up, in code, when the race starts -
    /// so the race scenes stay exactly as they are for the Quest. Called first thing by <see cref="RaceManager"/>
    /// (before the chosen bike and rider are put on), only when <see cref="FlatMode.IsActive"/>.
    ///
    /// Chase view: the camera leaves the seat and follows the bike from behind (<see cref="FlatChaseCamera"/>);
    ///             the player's rider is shown like an opponent (whole body, leans into turns);
    ///             with BikeHUD.screenLayout off, the old cockpit HUD moves to the top left corner of the screen.
    /// Cockpit view: the camera stays in the rider's eyes, looking slightly down at the cockpit HUD (like the desktop view).
    /// Both: on-screen controls and the pause menu (<see cref="FlatControls"/>).
    /// </summary>
    public static class FlatRaceRig
    {
        public static void Setup(RaceManager race)
        {
            BikeInput input = race.input;
            HoverbikeController bike = race.bike;
            if (bike == null) return;

            var controls = new GameObject("Flat Controls").AddComponent<FlatControls>();
            controls.race = race;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(controls.gameObject, race.gameObject.scene);

            HeadPoseTracker head = input != null ? input.head : null;
            Camera cam = head != null ? head.GetComponent<Camera>() : bike.GetComponentInChildren<Camera>();

            if (FlatSettings.CameraView == FlatCameraView.Cockpit)
            {
                if (input != null) input.desktopPitch = FlatProfile.Active.cockpitPitch;
                if (cam != null && !cam.TryGetComponent(out FlatCameraFit _))
                    cam.gameObject.AddComponent<FlatCameraFit>().mode = FlatCameraFit.Mode.Portrait;
                return;
            }

            // ---- Chase view ----
            if (input != null) input.head = null; // rider becomes a "normal" rider: visible head, leans with the steering
            if (cam != null)
            {
                cam.transform.SetParent(null, true);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cam.gameObject, race.gameObject.scene);
                if (head != null) head.enabled = false;
                cam.nearClipPlane = Mathf.Max(cam.nearClipPlane, 0.1f);
                var chase = cam.gameObject.AddComponent<FlatChaseCamera>();
                chase.bike = bike;
            }

            // The cockpit HUD can't be read from behind the bike: show it in the top left corner of the screen
            // (portrait too: the pause button is top right, the controls at the bottom).
            // The HUD canvas content reaches about 130 units above its own top edge (energy bar, extra slot), hence the offset.
            foreach (BikeHUD hud in bike.GetComponentsInChildren<BikeHUD>(true))
            {
                if (hud.screenLayout) continue; // builds its own phone layout on the screen
                if (!hud.TryGetComponent(out Canvas canvas)) continue;
                FlatControls.MoveCanvasToScreen(canvas, new Vector2(0f, 1f), new Vector2(30f, -135f), 0.85f, 10,
                                                new Vector2(20f, -135f), 0.8f);
            }
        }
    }
}
