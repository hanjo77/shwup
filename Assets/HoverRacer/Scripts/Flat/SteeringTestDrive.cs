using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode, options: a "test drive" for tilt and head steering. The player's bike laps the Starter Track
    /// (just the bare road from the baked <see cref="TrackLayout"/>: no pads, no extras, no opponents) inside the
    /// options page, steered live with the current settings, so full lock, dead zone and calibration can be tuned
    /// and felt in real corners at once. Holding a finger on the picture brakes.
    ///
    /// Everything is built in code: a small world far below the scene (road mesh, neon edges, bike, light, its own
    /// camera) that renders into a RenderTexture shown by this RawImage. The bike does not use the physics: it drives
    /// along the road in "track coordinates" (distance along the road, sideways offset, heading relative to the road),
    /// turns like a real bike (<see cref="HoverbikeProfile.steerRate"/> at test speed) and slides along the edges.
    /// Created by <see cref="OptionsMenu"/>; the world only exists while this view is enabled.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class SteeringTestDrive : MonoBehaviour
    {
        /// <summary>True while a test drive is on screen (FlatControls then keeps the orientation for tilt steering).</summary>
        public static bool Running => running != null && running.isActiveAndEnabled;
        static SteeringTestDrive running;

        /// <summary>The catalog track the test drive uses (falls back to the first track with a baked layout).</summary>
        public const string TrackId = "starter";

        // Far away from every scene, so neither camera sees the other world
        static readonly Vector3 WorldOrigin = new Vector3(0f, -20000f, 0f);

        const float TextureTileLength = 12f;  // metres of road per texture repeat
        const float EdgeHeight = 0.5f;
        const float HoverHeight = 0.55f;
        const float LeanDegrees = 22f;
        const float BrakedSpeedShare = 0.35f; // speed while a finger holds the picture, as a share of the test speed
        const float SpeedChange = 0.8f;       // share of the test speed gained / lost per second

        static readonly Color Sky = new Color(0.01f, 0.01f, 0.04f);
        static readonly Color Cyan = new Color(0.1f, 0.95f, 1f);
        static readonly Color Magenta = new Color(1f, 0.15f, 0.8f);

        RawImage image;
        RenderTexture texture;
        GameObject world;
        Camera cam;
        Transform bike, bikeModel;
        Material roadMaterial, edgeMaterial;
        Mesh roadMesh, edgeMesh;
        RectTransform fill, rawMark, deadzoneBand;

        // The road as a polyline: per sample position, half width (pointing right), normal, distance from the start
        Vector3[] centre, right, up;
        float[] distance, yawPerMetre;
        float length;
        bool closed;

        // Bike state in track coordinates
        float along, x, heading, speed01 = 1f, steerShown;
        float topSpeed = 60f, turnRate = 60f;
        bool calibratePending;

        /// <summary>Builds the view under <paramref name="parent"/>; place it with its RectTransform.</summary>
        public static SteeringTestDrive Create(RectTransform parent)
        {
            var go = new GameObject("Steering Test Drive", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            go.SetActive(false); // the caller shows it
            return go.AddComponent<SteeringTestDrive>();
        }

        // ======================================================================== Enable / disable

        void OnEnable()
        {
            running = this;
            if (image == null) BuildUi();
            if (world == null) BuildWorld();
            world.SetActive(true);
            ShowBike();
            Restart();
            ResetTracking();
        }

        void OnDisable()
        {
            if (running == this) running = null;
            if (world != null) world.SetActive(false);
            FlatScreen.SetAutoRotate(true);
        }

        void OnDestroy()
        {
            if (world != null) Destroy(world);
            if (roadMaterial != null) Destroy(roadMaterial.mainTexture);
            foreach (Object o in new Object[] { roadMaterial, edgeMaterial, roadMesh, edgeMesh })
                if (o != null) Destroy(o);
            ReleaseTexture();
        }

        /// <summary>Back to the start line, straight ahead, at speed.</summary>
        void Restart()
        {
            along = 0f;
            x = 0f;
            heading = 0f;
            speed01 = 1f;
            steerShown = 0f;
        }

        /// <summary>
        /// Starts the steering afresh: the current phone / head angle becomes "straight ahead" and the smoothing is cleared.
        /// Called when the test drive starts and after every change of a steering setting. Head steering may not see
        /// the face yet (camera still starting): then it calibrates as soon as it does.
        /// </summary>
        public void ResetTracking()
        {
            steerShown = 0f;
            calibratePending = true;
            TryCalibrate();
        }

        void TryCalibrate()
        {
            if (!calibratePending) return;
            if (FlatSettings.Steering == FlatSteering.Head && !FaceTiltTracker.Instance.IsTracking) return;
            FlatControls.Calibrate();
            calibratePending = false;
        }

        // ======================================================================== Driving

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); // the race behind may be paused (time scale 0)
            FitTexture();
            TryCalibrate();

            // Tilt steering: turning the phone like a wheel must not flip the screen (same rule as in the race)
            FlatScreen.SetAutoRotate(FlatSettings.Steering != FlatSteering.Tilt);

            float steer = FlatControls.PreviewSteer(out float raw);
            bool braking = FingerOnView();
            if (!Application.isMobilePlatform)
            {
                // Editor / desktop preview: arrow keys stand in for the phone
                float keys = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                if (keys != 0f) steer = raw = keys;
                if (Input.GetKey(KeyCode.DownArrow)) braking = true;
            }

            // Speed: full test speed, or slowed down while braking
            speed01 = Mathf.MoveTowards(speed01, braking ? BrakedSpeedShare : 1f, SpeedChange * dt);
            float speed = topSpeed * speed01;
            float rate = turnRate * Mathf.Lerp(1.4f, 1f, speed01); // slower = turns a bit tighter, like the real bike

            // Track coordinates: the bike turns by steering, the road turns under it in the corners
            float forward = Mathf.Cos(heading * Mathf.Deg2Rad) * speed * dt;
            heading += steer * rate * dt - YawPerMetre(along) * forward;
            heading = Mathf.Clamp(heading, -75f, 75f);
            x += Mathf.Sin(heading * Mathf.Deg2Rad) * speed * dt;
            along += forward;
            if (closed) along = Mathf.Repeat(along, length);
            else if (along > length) Restart();

            // Edges: scrape along and get straightened out
            Sample(along, out Vector3 c, out Vector3 r, out Vector3 n, out Vector3 t);
            float limit = Mathf.Max(0.5f, r.magnitude - 0.9f);
            if (Mathf.Abs(x) > limit)
            {
                x = Mathf.Clamp(x, -limit, limit);
                if (Mathf.Sign(heading) == Mathf.Sign(x)) heading *= Mathf.Exp(-10f * dt);
            }

            steerShown = Mathf.Lerp(steerShown, steer, 1f - Mathf.Exp(-14f * dt));
            Quaternion road = Quaternion.LookRotation(t, n);
            Quaternion body = road * Quaternion.Euler(0f, heading, 0f);
            Vector3 position = c + r.normalized * x + n * (HoverHeight + Mathf.Sin(Time.unscaledTime * 3f) * 0.03f);
            bike.localPosition = position;
            bike.localRotation = body * Quaternion.Euler(0f, 0f, -steerShown * LeanDegrees); // only the model leans

            UpdateCamera(position, body, dt);
            UpdateBar(raw);
        }

        /// <summary>A finger (or the mouse in the editor) held on the picture brakes.</summary>
        bool FingerOnView()
        {
            RectTransform rt = image.rectTransform;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled &&
                    RectTransformUtility.RectangleContainsScreenPoint(rt, touch.position, null)) return true;
            }
            return !Application.isMobilePlatform && Input.GetMouseButton(0) &&
                   RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, null);
        }

        /// <summary>
        /// The camera view from the settings (chase or cockpit), like in the race: it follows the bike's body,
        /// never the leaning model. The cockpit view hides the rider (it would sit in the camera).
        /// </summary>
        void UpdateCamera(Vector3 bikePos, Quaternion body, float dt)
        {
            FlatProfile p = FlatProfile.Active;
            float pb = cam.aspect < 1f ? 1f : 0f; // upright view: the portrait chase values
            bool cockpit = FlatSettings.CameraView == FlatCameraView.Cockpit;
            ShowRider(!cockpit);
            if (cockpit)
            {
                cam.transform.localPosition = bikePos + body * p.testDriveCockpitEye;
                cam.transform.localRotation = body * Quaternion.Euler(p.cockpitPitch, 0f, 0f);
                cam.fieldOfView = Mathf.Lerp(p.baseFov, p.portraitFov, pb) +
                                  Mathf.Lerp(p.speedFov, p.portraitSpeedFov, pb) * p.testDriveSpeedShare * speed01;
                return;
            }
            float chaseDistance = Mathf.Lerp(p.chaseDistance, p.portraitChaseDistance, pb);
            float height = Mathf.Lerp(p.chaseHeight, p.portraitChaseHeight, pb);
            float lookHeight = Mathf.Lerp(p.lookHeight, p.portraitLookHeight, pb);
            float lookAhead = Mathf.Lerp(p.lookAhead, p.portraitLookAhead, pb);

            Transform c = cam.transform;
            Vector3 desired = bikePos + body * new Vector3(0f, height, -chaseDistance);
            c.localPosition = Vector3.Lerp(c.localPosition, desired, 1f - Mathf.Exp(-p.positionStiffness * dt));
            Vector3 look = bikePos + body * new Vector3(0f, lookHeight, lookAhead);
            Quaternion target = Quaternion.LookRotation(look - c.localPosition, body * Vector3.up);
            c.localRotation = Quaternion.Slerp(c.localRotation, target, 1f - Mathf.Exp(-p.rotationStiffness * dt));
            cam.fieldOfView = Mathf.Lerp(p.baseFov, p.portraitFov, pb) +
                              Mathf.Lerp(p.speedFov, p.portraitSpeedFov, pb) * FlatProfile.Active.testDriveSpeedShare * speed01;
        }

        bool riderShown = true;

        void ShowRider(bool on)
        {
            if (on == riderShown) return;
            riderShown = on;
            foreach (Transform child in bikeModel)
                if (child.name.StartsWith(BikeDefinition.RiderObjectName)) child.gameObject.SetActive(on);
        }

        /// <summary>Bar under the picture: steering from the centre, the raw signal as a tick, the dead zone shaded.</summary>
        void UpdateBar(float raw)
        {
            float s = Mathf.Clamp(steerShown, -1f, 1f);
            fill.anchorMin = new Vector2(0.5f + Mathf.Min(0f, s) * 0.5f, 0f);
            fill.anchorMax = new Vector2(0.5f + Mathf.Max(0f, s) * 0.5f, 1f);
            float r = 0.5f + Mathf.Clamp(raw, -1f, 1f) * 0.5f;
            rawMark.anchorMin = new Vector2(r, 0f);
            rawMark.anchorMax = new Vector2(r, 1f);
            float dz = FlatSettings.DeadzonePercent / 100f * 0.5f;
            deadzoneBand.anchorMin = new Vector2(0.5f - dz, 0f);
            deadzoneBand.anchorMax = new Vector2(0.5f + dz, 1f);
        }

        // ======================================================================== Road maths

        /// <summary>Index of the segment that contains distance <paramref name="s"/> and the share into it (0..1).</summary>
        int Segment(float s, out float f)
        {
            int count = closed ? centre.Length : centre.Length - 1;
            int lo = 0, hi = count - 1;
            while (lo < hi) // binary search on the distances
            {
                int mid = (lo + hi + 1) / 2;
                if (distance[mid] <= s) lo = mid; else hi = mid - 1;
            }
            float segLength = distance[lo + 1] - distance[lo];
            f = segLength > 1e-4f ? Mathf.Clamp01((s - distance[lo]) / segLength) : 0f;
            return lo;
        }

        void Sample(float s, out Vector3 c, out Vector3 r, out Vector3 n, out Vector3 t)
        {
            int i = Segment(s, out float f);
            int j = (i + 1) % centre.Length;
            c = Vector3.Lerp(centre[i], centre[j], f);
            r = Vector3.Lerp(right[i], right[j], f);
            n = Vector3.Slerp(up[i], up[j], f).normalized;
            t = centre[j] - centre[i];
            if (t.sqrMagnitude < 1e-6f) t = Vector3.Cross(r, n);
            t = Vector3.ProjectOnPlane(t, n).normalized;
        }

        float YawPerMetre(float s)
        {
            int i = Segment(s, out _);
            return yawPerMetre[i];
        }

        /// <summary>The Starter Track's baked shape, or a long straight when the catalog has no usable layout.</summary>
        void LoadLayout()
        {
            TrackLayout layout = null;
            ContentCatalog catalog = RaceSelection.Catalog;
            if (catalog != null)
            {
                foreach (TrackDefinition track in catalog.tracks)
                    if (track != null && track.Id == TrackId && track.layout != null && track.layout.IsValid) layout = track.layout;
                if (layout == null)
                    foreach (TrackDefinition track in catalog.tracks)
                        if (layout == null && track != null && track.layout != null && track.layout.IsValid) layout = track.layout;
            }
            if (layout != null)
            {
                centre = layout.centre;
                right = layout.right;
                up = layout.up;
                closed = layout.closed;
            }
            else
            {
                const int samples = 300;
                centre = new Vector3[samples];
                right = new Vector3[samples];
                up = new Vector3[samples];
                for (int i = 0; i < samples; i++)
                {
                    centre[i] = new Vector3(0f, 0f, i * 8f);
                    right[i] = new Vector3(7f, 0f, 0f);
                    up[i] = Vector3.up;
                }
                closed = false;
            }

            // Distances along the road and how much the road turns (around its normal) per metre
            int n = centre.Length;
            int segments = closed ? n : n - 1;
            distance = new float[segments + 1];
            yawPerMetre = new float[segments];
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % n;
                float segLength = Vector3.Distance(centre[i], centre[j]);
                distance[i + 1] = distance[i] + segLength;
                Vector3 t0 = Vector3.ProjectOnPlane(centre[j] - centre[i], up[i]);
                Vector3 t1 = Vector3.ProjectOnPlane(centre[(j + 1) % n] - centre[j], up[i]);
                bool last = !closed && i == segments - 1;
                yawPerMetre[i] = last || segLength < 1e-3f ? 0f : Vector3.SignedAngle(t0, t1, up[i]) / segLength;
            }
            length = distance[segments];
        }

        // ======================================================================== Render texture

        /// <summary>Keeps the picture as sharp as the view is big on screen (the phone may turn).</summary>
        void FitTexture()
        {
            Canvas canvas = image.canvas != null ? image.canvas.rootCanvas : null;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Vector2 size = image.rectTransform.rect.size * scale * FlatProfile.Active.renderScale;
            int w = Mathf.Clamp(Mathf.RoundToInt(size.x), 16, 2048);
            int h = Mathf.Clamp(Mathf.RoundToInt(size.y), 16, 2048);
            if (texture != null && texture.width == w && texture.height == h) return;
            ReleaseTexture();
            texture = new RenderTexture(w, h, 24) { name = "Test Drive View", antiAliasing = 2 };
            texture.Create();
            cam.targetTexture = texture;
            cam.aspect = (float)w / h;
            image.texture = texture;
        }

        void ReleaseTexture()
        {
            if (texture == null) return;
            if (cam != null) cam.targetTexture = null;
            texture.Release();
            Destroy(texture);
            texture = null;
        }

        // ======================================================================== Building

        void BuildUi()
        {
            image = GetComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.white;

            // Neon frame around the picture
            var outline = gameObject.AddComponent<Outline>();
            outline.effectColor = Cyan;
            outline.effectDistance = new Vector2(3f, -3f);

            // Steering bar along the bottom edge
            RectTransform bar = UiRect("Steering Bar", (RectTransform)transform, new Color(0f, 0f, 0f, 0.6f));
            bar.anchorMin = new Vector2(0.08f, 0.04f);
            bar.anchorMax = new Vector2(0.92f, 0.09f);
            deadzoneBand = UiRect("Dead Zone", bar, new Color(1f, 1f, 1f, 0.15f));
            fill = UiRect("Steering", bar, Cyan);
            RectTransform centreMark = UiRect("Centre", bar, new Color(1f, 1f, 1f, 0.6f));
            centreMark.anchorMin = new Vector2(0.5f, 0f);
            centreMark.anchorMax = new Vector2(0.5f, 1f);
            centreMark.sizeDelta = new Vector2(3f, 0f);
            rawMark = UiRect("Raw Signal", bar, Magenta);
            rawMark.sizeDelta = new Vector2(6f, 10f);
        }

        static RectTransform UiRect(string name, RectTransform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        void BuildWorld()
        {
            LoadLayout();
            world = new GameObject("Steering Test Drive World");
            world.transform.position = WorldOrigin;

            // Camera: only this little world, into the render texture
            var camGO = new GameObject("Test Drive Camera");
            camGO.transform.SetParent(world.transform, false);
            cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Sky;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 800f;
            cam.depth = -100f;

            // Light for the bike's lit materials (only while the test drive is open)
            var lightGO = new GameObject("Test Drive Light");
            lightGO.transform.SetParent(world.transform, false);
            lightGO.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Texture");
            roadMaterial = new Material(unlit) { name = "Test Drive Road", mainTexture = RoadTexture() };
            edgeMaterial = new Material(unlit) { name = "Test Drive Edges", color = Cyan };
            BuildRoadMeshes();
            MeshObject("Road", roadMesh, roadMaterial);
            MeshObject("Edges", edgeMesh, edgeMaterial);

            var bikeGO = new GameObject("Bike");
            bikeGO.transform.SetParent(world.transform, false);
            bike = bikeGO.transform;
            var modelGO = new GameObject("Visual");
            modelGO.transform.SetParent(bike, false);
            bikeModel = modelGO.transform;
        }

        /// <summary>Road ribbon (texture runs along the road) and low neon walls on both edges, each one mesh.</summary>
        void BuildRoadMeshes()
        {
            int n = centre.Length;
            int rings = closed ? n + 1 : n; // closed: repeat the first sample so the texture runs on without a seam
            var roadVerts = new Vector3[rings * 2];
            var roadUv = new Vector2[rings * 2];
            var edgeVerts = new Vector3[rings * 4];
            for (int k = 0; k < rings; k++)
            {
                int i = k % n;
                float s = k < distance.Length ? distance[k] : length;
                Vector3 l = centre[i] - right[i], r = centre[i] + right[i], lift = up[i].normalized * EdgeHeight;
                roadVerts[k * 2] = l;
                roadVerts[k * 2 + 1] = r;
                roadUv[k * 2] = new Vector2(0f, s / TextureTileLength);
                roadUv[k * 2 + 1] = new Vector2(1f, s / TextureTileLength);
                edgeVerts[k * 4] = l;
                edgeVerts[k * 4 + 1] = l + lift;
                edgeVerts[k * 4 + 2] = r;
                edgeVerts[k * 4 + 3] = r + lift;
            }
            var roadTris = new int[(rings - 1) * 6];
            var edgeTris = new int[(rings - 1) * 24];
            for (int k = 0; k < rings - 1; k++)
            {
                int a = k * 2, b = a + 2;
                int[] quad = { a, b, a + 1, a + 1, b, b + 1 };
                quad.CopyTo(roadTris, k * 6);
                for (int side = 0; side < 2; side++)
                {
                    int e = k * 4 + side * 2, f = e + 4;
                    // Both faces, so the walls show from the road and from outside
                    int[] wall = { e, e + 1, f, f, e + 1, f + 1, e, f, e + 1, f, f + 1, e + 1 };
                    wall.CopyTo(edgeTris, k * 24 + side * 12);
                }
            }
            roadMesh = new Mesh { name = "Test Drive Road", vertices = roadVerts, uv = roadUv, triangles = roadTris };
            roadMesh.RecalculateNormals();
            roadMesh.RecalculateBounds();
            edgeMesh = new Mesh { name = "Test Drive Edges", vertices = edgeVerts, triangles = edgeTris };
            edgeMesh.RecalculateBounds();
        }

        void MeshObject(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(world.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>The chosen bike (model, paint, rider) and its handling: turn rate at test speed, like in the race.</summary>
        void ShowBike()
        {
            BikeDefinition def = RaceSelection.Bike;
            BikeDefinition.ShowModel(bikeModel, def != null ? def.modelPrefab : null, def != null ? def.PaintColor : (Color?)null);
            BikeDefinition.ShowRider(bikeModel, def != null ? def.rider : null, def);
            riderShown = true; // a fresh rider is visible; UpdateCamera hides it again in the cockpit view
            if ((def == null || def.modelPrefab == null) && bikeModel.Find("Placeholder") == null)
            {
                // No model in the catalog: a simple neon block, so there is still something to steer
                GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "Placeholder";
                Destroy(block.GetComponent<Collider>());
                block.transform.SetParent(bikeModel, false);
                block.transform.localScale = new Vector3(0.8f, 0.5f, 2.2f);
                block.GetComponent<MeshRenderer>().sharedMaterial = edgeMaterial;
            }
            foreach (Renderer r in bikeModel.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            HoverbikeProfile profile = def != null ? def.profile : null;
            float maxSpeed = profile != null ? profile.maxSpeed : 75f;
            float rate = profile != null ? profile.steerRate : 85f;
            float highSpeedFactor = profile != null ? profile.highSpeedSteerFactor : 0.55f;
            float share = FlatProfile.Active.testDriveSpeedShare;
            topSpeed = maxSpeed * share;
            turnRate = rate * Mathf.Lerp(1f, highSpeedFactor, share);
        }

        /// <summary>Dark road with a grid, a dashed centre line and glowing edges (one repeat = <see cref="TextureTileLength"/> m).</summary>
        static Texture2D RoadTexture()
        {
            const int w = 128, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Test Drive Road", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var asphalt = new Color(0.05f, 0.05f, 0.1f);
            var grid = new Color(0.12f, 0.1f, 0.3f);
            var pixels = new Color[w * h];
            for (int py = 0; py < h; py++)
            {
                for (int px = 0; px < w; px++)
                {
                    Color c = asphalt;
                    if (px % 32 < 2 || py % 64 < 2) c = grid;
                    if (Mathf.Abs(px - w / 2) < 2 && py < h / 2) c = new Color(0.8f, 0.8f, 0.9f);   // dashed centre line
                    if (px < 4 || px >= w - 4) c = Cyan;                                         // edges
                    else if (px < 7 || px >= w - 7) c = Magenta;
                    pixels[py * w + px] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return tex;
        }
    }
}
