using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HoverRacer
{
    /// <summary>
    /// Flat screens only (desktop, phones, web; never in VR - no forced camera motion there): after the finish a camera
    /// circles around the player's own bike - during the winner's honour lap, and with <see cref="RaceProfile.orbitForEveryPlace"/>
    /// also after any other place while the bike rolls out. It keeps circling once the bike has stopped.
    ///
    /// It is a camera of its own ("Honour Lap Camera", a copy of the player's camera settings); the player's camera is
    /// only switched off. So the cockpit camera stays where the rider's body expects it, and the chase camera is
    /// untouched. The orbit starts from the player's view and glides out to its circle (<see cref="RaceProfile.orbitBlendSeconds"/>).
    ///
    /// It never moves through anything: a sphere is cast from the bike to where the camera wants to be, and the camera
    /// comes closer when a wall, the track or the ground is in between (at once), and moves back out gently once the
    /// way is clear. Bikes (own and others) are ignored, so a passing opponent does not make it jump.
    /// Started by <see cref="RaceManager"/> at the finish.
    /// </summary>
    [DefaultExecutionOrder(200)] // after the bike, the rider pose and every other camera script
    public class HonourLapCamera : MonoBehaviour
    {
        /// <summary>The camera that circles the bike (the scene's main camera while it runs).</summary>
        public Camera Camera { get; private set; }

        /// <summary>The race profile it was started with (also holds the result panel layout for the orbit view).</summary>
        public RaceProfile Profile => profile;

        HoverbikeController bike;
        RaceProfile profile;
        BikeHUD[] huds = new BikeHUD[0];

        float angle;        // degrees around the bike's up axis, 0 = straight behind
        float elapsed;
        float distanceLimit = float.MaxValue; // how far from the look point the camera may be (walls in between)
        Vector3 smoothedUp, smoothedForward;

        // Where the player's view was when the orbit started, in the bike's own space (it rides along while blending out)
        Vector3 startLocalPosition;
        Quaternion startLocalRotation;
        float startFov;

        readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>True when this platform gets the orbit (flat screens, never with a headset on).</summary>
        public static bool Allowed => FlatMode.IsActive || !UnityEngine.XR.XRSettings.isDeviceActive;

        /// <summary>
        /// Switches from <paramref name="playerCamera"/> to a new camera that circles <paramref name="target"/>.
        /// Returns null when nothing changes (VR, orbit switched off, no camera).
        /// </summary>
        public static HonourLapCamera Begin(HoverbikeController target, Camera playerCamera, RaceProfile settings)
        {
            if (!Allowed || settings == null || !settings.honourLapOrbit || target == null || playerCamera == null) return null;

            var go = new GameObject("Honour Lap Camera");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, target.gameObject.scene);
            var orbit = go.AddComponent<HonourLapCamera>();
            orbit.bike = target;
            orbit.profile = settings;

            Camera cam = go.AddComponent<Camera>();
            cam.CopyFrom(playerCamera); // field of view, clear flags, culling mask ... and the player's pose
            cam.targetTexture = null;
            cam.nearClipPlane = Mathf.Max(cam.nearClipPlane, 0.1f);
            go.tag = "MainCamera";
            CopyUrpSettings(playerCamera, cam);
            orbit.Camera = cam;

            // From now on Camera.main is the orbit camera (the result screen and trophy use it)
            playerCamera.enabled = false;

            Transform b = target.transform;
            orbit.startLocalPosition = b.InverseTransformPoint(cam.transform.position);
            orbit.startLocalRotation = Quaternion.Inverse(b.rotation) * cam.transform.rotation;
            orbit.startFov = cam.fieldOfView;
            orbit.smoothedUp = b.up;
            orbit.smoothedForward = b.forward;
            // Chase view: start circling from where the camera already is; cockpit view: from straight behind
            orbit.angle = HonourLapOrbitMath.StartAngle(cam.transform.position - b.position, b.forward, b.up);

            orbit.PrepareRider();
            orbit.huds = FindObjectsByType<BikeHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None); // some sit on the screen, not on the bike
            return orbit;
        }

        // ---- Rider fade-in ----
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        const string FadeKeyword = "_DITHER_FADE";
        readonly System.Collections.Generic.List<Renderer> fading = new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<Material[]> originalMaterials = new System.Collections.Generic.List<Material[]>();
        readonly System.Collections.Generic.List<Material> fadeMaterials = new System.Collections.Generic.List<Material>();
        MaterialPropertyBlock fadeBlock;
        bool fadeDone;

        /// <summary>
        /// From outside the rider must be complete: the player's hidden head comes back, and with "My body" off in the
        /// options a rider is put on just for this view. Both start invisible and fade in once the camera has moved out.
        /// </summary>
        void PrepareRider()
        {
            RiderRig[] riders = bike.GetComponentsInChildren<RiderRig>(true);
            if (riders.Length == 0)
            {
                BikeDefinition chosen = RaceSelection.Bike;
                if (chosen != null && chosen.rider != null && bike.visual != null)
                {
                    // No player head: posed like an opponent rider (whole body, leans with the steering)
                    RiderRig added = BikeDefinition.ShowRider(bike.visual, chosen.rider, chosen, bike.input, null);
                    if (added != null) fading.AddRange(added.GetComponentsInChildren<Renderer>(true));
                }
            }
            foreach (RiderRig rider in riders) fading.AddRange(rider.ShowHead());
            fadeBlock = new MaterialPropertyBlock();
            // Fading copies of the materials (with the dither keyword) only while fading; the originals come back afterwards
            foreach (Renderer r in fading)
            {
                Material[] own = r.sharedMaterials;
                originalMaterials.Add(own);
                var copies = new Material[own.Length];
                for (int i = 0; i < own.Length; i++)
                {
                    if (own[i] == null || !own[i].HasProperty(FadeId)) { copies[i] = own[i]; continue; }
                    copies[i] = new Material(own[i]);
                    copies[i].EnableKeyword(FadeKeyword);
                    fadeMaterials.Add(copies[i]);
                }
                r.sharedMaterials = copies;
            }
            SetFade(0f);
        }

        void EndFade()
        {
            SetFade(1f);
            for (int i = 0; i < fading.Count; i++)
                if (fading[i] != null) fading[i].sharedMaterials = originalMaterials[i];
            foreach (Material m in fadeMaterials) if (m != null) Destroy(m);
            fadeMaterials.Clear();
            fadeDone = true;
        }

        void SetFade(float fade)
        {
            foreach (Renderer r in fading)
            {
                if (r == null) continue;
                r.GetPropertyBlock(fadeBlock); // keeps the paint colour set by BikeDefinition.ApplyPaint
                fadeBlock.SetFloat(FadeId, fade);
                r.SetPropertyBlock(fadeBlock);
            }
        }

        /// <summary>Starts a third into the camera's way out (the head would otherwise pop up right in front of it).</summary>
        void UpdateRiderFade()
        {
            if (fadeDone || fading.Count == 0) return;
            float start = Mathf.Max(0f, profile.orbitBlendSeconds) * 0.3f;
            float fade = profile.orbitRiderFadeSeconds > 0f ? Mathf.Clamp01((elapsed - start) / profile.orbitRiderFadeSeconds)
                                                             : (elapsed >= start ? 1f : 0f);
            if (fade >= 1f) EndFade();
            else SetFade(fade);
        }

        static void CopyUrpSettings(Camera from, Camera to)
        {
            UniversalAdditionalCameraData src = from.GetUniversalAdditionalCameraData();
            UniversalAdditionalCameraData dst = to.GetUniversalAdditionalCameraData();
            if (src == null || dst == null) return;
            dst.renderType = CameraRenderType.Base;
            dst.renderPostProcessing = src.renderPostProcessing;
            dst.antialiasing = src.antialiasing;
            dst.antialiasingQuality = src.antialiasingQuality;
            dst.renderShadows = src.renderShadows;
            dst.stopNaN = src.stopNaN;
            dst.dithering = src.dithering;
            dst.volumeLayerMask = src.volumeLayerMask;
            dst.volumeTrigger = to.transform;
        }

        void OnDestroy()
        {
            foreach (Material m in fadeMaterials) if (m != null) Destroy(m);
            foreach (BikeHUD hud in huds) if (hud != null) hud.Visibility = 1f;
        }

        void LateUpdate()
        {
            if (bike == null || Camera == null) return;
            RaceProfile p = profile;
            float dt = Time.deltaTime;
            elapsed += dt;
            angle = Mathf.Repeat(angle + p.orbitDegreesPerSecond * dt, 360f);
            float blend = HonourLapOrbitMath.Smootherstep(p.orbitBlendSeconds > 0f ? elapsed / p.orbitBlendSeconds : 1f);

            UpdateRiderFade();
            // The race HUD fades out while the camera moves out (it only makes sense from the rider's seat)
            foreach (BikeHUD hud in huds) if (hud != null) hud.Visibility = 1f - blend;

            // Follow the bike's body (not the leaning model), smoothed, so bumps don't shake the picture;
            // the track's up direction keeps the circle level with the road, also in loops and tubes
            Transform b = bike.transform;
            float r = 1f - Mathf.Exp(-p.orbitRotationStiffness * dt);
            smoothedUp = Vector3.Slerp(smoothedUp, b.up, r).normalized;
            smoothedForward = Vector3.Slerp(smoothedForward, b.forward, r).normalized;

            Vector3 lookAt = b.position + smoothedUp * p.orbitLookHeight;
            Vector3 orbitPosition = lookAt + HonourLapOrbitMath.Offset(angle, smoothedForward, smoothedUp, p.orbitDistance,
                                                                      p.orbitHeight - p.orbitLookHeight);
            Vector3 wanted = Vector3.Lerp(b.TransformPoint(startLocalPosition), orbitPosition, blend);

            // Never through a wall: come closer when something is between the bike and the camera
            Vector3 toCamera = wanted - lookAt;
            float wantedDistance = toCamera.magnitude;
            Vector3 position = wanted;
            if (wantedDistance > 1e-3f)
            {
                Vector3 dir = toCamera / wantedDistance;
                float free = FreeDistance(lookAt, dir, wantedDistance);
                if (distanceLimit == float.MaxValue) distanceLimit = free;
                distanceLimit = HonourLapOrbitMath.EaseLimit(distanceLimit, free, p.orbitReturnSpeed, dt);
                position = lookAt + dir * Mathf.Min(wantedDistance, distanceLimit);
            }

            Quaternion look = (lookAt - position).sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(lookAt - position, smoothedUp) * Quaternion.Euler(-p.orbitAimRaise, 0f, 0f) // tilt up: bike lower in the picture
                : b.rotation * startLocalRotation;
            transform.SetPositionAndRotation(position, Quaternion.Slerp(b.rotation * startLocalRotation, look, blend));
            Camera.fieldOfView = Mathf.Lerp(startFov, TargetFov(p), blend);
        }

        /// <summary>Wider on upright phones, so the bike and its surroundings still fit across the screen.</summary>
        float TargetFov(RaceProfile p)
        {
            float fov = p.orbitFov;
            if (p.orbitMinHorizontalFov > 0f) fov = Mathf.Max(fov, FlatScreen.VerticalFov(p.orbitMinHorizontalFov, Camera.aspect));
            return Mathf.Min(fov, 100f);
        }

        /// <summary>How far a sphere gets from <paramref name="origin"/> along <paramref name="dir"/> before it touches something (bikes ignored).</summary>
        float FreeDistance(Vector3 origin, Vector3 dir, float maxDistance)
        {
            float radius = Mathf.Max(0.05f, profile.orbitCollisionRadius);
            int mask = Physics.DefaultRaycastLayers & ~(1 << DrawOnTop.Layer);
            int count = Physics.SphereCastNonAlloc(origin, radius, dir, hits, maxDistance, mask, QueryTriggerInteraction.Ignore);
            float nearest = maxDistance;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance <= 0f) continue; // the sphere started inside it (e.g. the rider's seat)
                Collider c = hit.collider;
                if (c == null || c.transform.IsChildOf(transform)) continue; // the result panel riding on this camera
                Rigidbody body = c.attachedRigidbody;
                if (body != null && body.GetComponent<HoverbikeController>() != null) continue; // any bike
                nearest = Mathf.Min(nearest, hit.distance);
            }
            return Mathf.Max(Mathf.Min(profile.orbitMinDistance, maxDistance), nearest);
        }
    }

    /// <summary>The orbit's geometry, kept apart so it can be tested in EditMode.</summary>
    public static class HonourLapOrbitMath
    {
        /// <summary>
        /// Angle (degrees, 0 = straight behind the bike, growing counter-clockwise seen from above) of a camera at
        /// <paramref name="offset"/> from the bike. 0 when the camera sits (almost) on the bike's up axis, like in the cockpit.
        /// </summary>
        public static float StartAngle(Vector3 offset, Vector3 forward, Vector3 up)
        {
            Vector3 flat = Vector3.ProjectOnPlane(offset, up);
            Vector3 back = Vector3.ProjectOnPlane(-forward, up);
            if (flat.sqrMagnitude < 0.25f || back.sqrMagnitude < 1e-6f) return 0f;
            return Mathf.Repeat(Vector3.SignedAngle(back, flat, up), 360f);
        }

        /// <summary>Camera position relative to the look point: <paramref name="distance"/> out at <paramref name="angle"/>, <paramref name="height"/> up.</summary>
        public static Vector3 Offset(float angle, Vector3 forward, Vector3 up, float distance, float height)
        {
            Vector3 back = Vector3.ProjectOnPlane(-forward, up);
            if (back.sqrMagnitude < 1e-6f) back = Vector3.ProjectOnPlane(Vector3.forward, up);
            back.Normalize();
            return Quaternion.AngleAxis(angle, up) * back * distance + up.normalized * height;
        }

        /// <summary>
        /// The allowed distance jumps in at once when something comes between bike and camera (no clipping through walls)
        /// and grows back by at most <paramref name="returnSpeed"/> m/s once the way is clear (no jerk outwards).
        /// </summary>
        public static float EaseLimit(float current, float free, float returnSpeed, float dt)
        {
            if (free <= current) return free;
            return Mathf.Min(free, current + Mathf.Max(0f, returnSpeed) * dt);
        }

        /// <summary>0..1 with a soft start and a soft landing.</summary>
        public static float Smootherstep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }
    }
}
