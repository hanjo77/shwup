using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode, options: a "test drive" for tilt and head steering. The player's bike races down an endless straight
    /// road inside the options page, steered live with the current settings, so full lock, dead zone and calibration
    /// can be tuned and felt at once (no race needed).
    ///
    /// Everything is built in code: a small world far below the scene (road, neon posts, bike, light, its own camera)
    /// that renders into a RenderTexture shown by this RawImage. The bike does not use the physics: it only turns like
    /// a real bike (<see cref="HoverbikeProfile.steerRate"/> at test speed) and slides along the road edges.
    /// Created by <see cref="OptionsMenu"/>; the world only exists while this view is enabled.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class SteeringTestDrive : MonoBehaviour
    {
        /// <summary>True while a test drive is on screen (FlatControls then keeps the orientation for tilt steering).</summary>
        public static bool Running => running != null && running.isActiveAndEnabled;
        static SteeringTestDrive running;

        // Far away from every scene, so neither camera sees the other world
        static readonly Vector3 WorldOrigin = new Vector3(0f, -20000f, 0f);

        const float RoadHalfWidth = 7f;
        const float RoadLength = 400f;
        const float TextureTileLength = 12f;  // metres of road per texture repeat
        const float PostSpacing = 12f;
        const int PostCount = 24;             // per side
        const float HoverHeight = 0.55f;
        const float LeanDegrees = 22f;

        static readonly Color Sky = new Color(0.01f, 0.01f, 0.04f);
        static readonly Color Cyan = new Color(0.1f, 0.95f, 1f);
        static readonly Color Magenta = new Color(1f, 0.15f, 0.8f);

        RawImage image;
        RenderTexture texture;
        GameObject world;
        Camera cam;
        Transform bike, bikeModel;
        Material roadMaterial;
        Transform[] posts;
        RectTransform fill, rawMark, deadzoneBand;

        float x, heading, steerShown, roadOffset;
        float speed = 60f, turnRate = 60f;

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
            x = 0f;
            heading = 0f;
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
            if (roadMaterial != null)
            {
                Destroy(roadMaterial.mainTexture);
                Destroy(roadMaterial);
            }
            ReleaseTexture();
        }

        // ======================================================================== Driving

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); // the race behind may be paused (time scale 0)
            FitTexture();

            // Tilt steering: turning the phone like a wheel must not flip the screen (same rule as in the race)
            FlatScreen.SetAutoRotate(FlatSettings.Steering != FlatSteering.Tilt);

            float steer = FlatControls.PreviewSteer(out float raw);
            if (!Application.isMobilePlatform)
            {
                // Editor / desktop preview: arrow keys stand in for the phone
                float keys = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                if (keys != 0f) steer = raw = keys;
            }

            // Turn like the real bike, then move sideways along the new heading
            heading += steer * turnRate * dt;
            heading = Mathf.Clamp(heading, -70f, 70f);
            float rad = heading * Mathf.Deg2Rad;
            x += Mathf.Sin(rad) * speed * dt;
            float limit = RoadHalfWidth - 0.9f;
            if (Mathf.Abs(x) > limit)
            {
                // Scraping along the edge: the wall straightens the bike out
                x = Mathf.Clamp(x, -limit, limit);
                if (Mathf.Sign(heading) == Mathf.Sign(x)) heading *= Mathf.Exp(-10f * dt);
            }

            // Endless road: the bike stays at z = 0, the world slides past
            float forward = Mathf.Cos(rad) * speed * dt;
            roadOffset = Mathf.Repeat(roadOffset + forward / TextureTileLength, 1f);
            roadMaterial.mainTextureOffset = new Vector2(0f, roadOffset);
            float span = PostSpacing * PostCount;
            foreach (Transform post in posts)
            {
                Vector3 p = post.localPosition;
                p.z -= forward;
                if (p.z < -PostSpacing * 3f) p.z += span;
                post.localPosition = p;
            }

            steerShown = Mathf.Lerp(steerShown, steer, 1f - Mathf.Exp(-14f * dt));
            bike.localPosition = new Vector3(x, HoverHeight + Mathf.Sin(Time.unscaledTime * 3f) * 0.03f, 0f);
            bike.localRotation = Quaternion.Euler(0f, heading, -steerShown * LeanDegrees);

            UpdateCamera(dt);
            UpdateBar(steer, raw);
        }

        void UpdateCamera(float dt)
        {
            FlatProfile p = FlatProfile.Active;
            float pb = cam.aspect < 1f ? 1f : 0f; // upright view: the portrait chase values
            float distance = Mathf.Lerp(p.chaseDistance, p.portraitChaseDistance, pb);
            float height = Mathf.Lerp(p.chaseHeight, p.portraitChaseHeight, pb);
            float lookHeight = Mathf.Lerp(p.lookHeight, p.portraitLookHeight, pb);
            float lookAhead = Mathf.Lerp(p.lookAhead, p.portraitLookAhead, pb);

            Quaternion yaw = Quaternion.Euler(0f, heading, 0f);
            Vector3 bikePos = new Vector3(x, HoverHeight, 0f);
            Vector3 desired = bikePos + yaw * new Vector3(0f, height, -distance);
            Transform c = cam.transform;
            c.localPosition = Vector3.Lerp(c.localPosition, desired, 1f - Mathf.Exp(-p.positionStiffness * dt));
            Vector3 look = bikePos + yaw * new Vector3(0f, lookHeight, lookAhead);
            Quaternion target = Quaternion.LookRotation(look - c.localPosition, Vector3.up);
            c.localRotation = Quaternion.Slerp(c.localRotation, target, 1f - Mathf.Exp(-p.rotationStiffness * dt));
            cam.fieldOfView = Mathf.Lerp(p.baseFov, p.portraitFov, pb) + Mathf.Lerp(p.speedFov, p.portraitSpeedFov, pb) * FlatProfile.Active.testDriveSpeedShare;
        }

        /// <summary>Bar under the picture: steering from the centre, the raw signal as a tick, the dead zone shaded.</summary>
        void UpdateBar(float steer, float raw)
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
            RectTransform centre = UiRect("Centre", bar, new Color(1f, 1f, 1f, 0.6f));
            centre.anchorMin = new Vector2(0.5f, 0f);
            centre.anchorMax = new Vector2(0.5f, 1f);
            centre.sizeDelta = new Vector2(3f, 0f);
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
            world = new GameObject("Steering Test Drive World");
            world.transform.position = WorldOrigin;

            // Camera: only this little world, into the render texture
            var camGO = new GameObject("Test Drive Camera");
            camGO.transform.SetParent(world.transform, false);
            camGO.transform.localPosition = new Vector3(0f, 2f, -5f);
            cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Sky;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = RoadLength;
            cam.depth = -100f;

            // Light for the bike's lit materials (only while the test drive is open)
            var lightGO = new GameObject("Test Drive Light");
            lightGO.transform.SetParent(world.transform, false);
            lightGO.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;

            // Road: one long quad, the texture scrolls
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Texture");
            roadMaterial = new Material(unlit) { name = "Test Drive Road", mainTexture = RoadTexture() };
            roadMaterial.mainTextureScale = new Vector2(1f, RoadLength / TextureTileLength);
            GameObject road = Primitive(PrimitiveType.Quad, "Road", roadMaterial);
            road.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            road.transform.localPosition = new Vector3(0f, 0f, RoadLength * 0.5f - 20f);
            road.transform.localScale = new Vector3(RoadHalfWidth * 2f, RoadLength, 1f);

            // Neon posts on both edges: they rush past, that's the feeling of speed
            var postMaterial = new Material(unlit) { name = "Test Drive Posts", color = Cyan };
            if (postMaterial.HasProperty("_BaseColor")) postMaterial.SetColor("_BaseColor", Cyan);
            posts = new Transform[PostCount * 2];
            for (int i = 0; i < PostCount; i++)
            {
                for (int side = 0; side < 2; side++)
                {
                    GameObject post = Primitive(PrimitiveType.Cube, "Post", postMaterial);
                    post.transform.localScale = new Vector3(0.25f, 1.2f, 0.25f);
                    post.transform.localPosition = new Vector3((side == 0 ? -1f : 1f) * (RoadHalfWidth + 0.3f), 0.6f, i * PostSpacing);
                    posts[i * 2 + side] = post.transform;
                }
            }

            var bikeGO = new GameObject("Bike");
            bikeGO.transform.SetParent(world.transform, false);
            bike = bikeGO.transform;
            var modelGO = new GameObject("Visual");
            modelGO.transform.SetParent(bike, false);
            bikeModel = modelGO.transform;
        }

        GameObject Primitive(PrimitiveType type, string name, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>()); // nothing to collide with, and keep the scene's physics clean
            go.transform.SetParent(world.transform, false);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>The chosen bike (model, paint, rider) and its handling: turn rate at test speed, like in the race.</summary>
        void ShowBike()
        {
            BikeDefinition def = RaceSelection.Bike;
            BikeDefinition.ShowModel(bikeModel, def != null ? def.modelPrefab : null, def != null ? def.PaintColor : (Color?)null);
            BikeDefinition.ShowRider(bikeModel, def != null ? def.rider : null, def);
            if (def == null || def.modelPrefab == null)
            {
                // No model in the catalog: a simple neon block, so there is still something to steer
                if (bikeModel.Find("Placeholder") == null)
                {
                    var block = Primitive(PrimitiveType.Cube, "Placeholder", new Material(roadMaterial.shader) { color = Magenta });
                    block.transform.SetParent(bikeModel, false);
                    block.transform.localScale = new Vector3(0.8f, 0.5f, 2.2f);
                }
            }
            foreach (Renderer r in bikeModel.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            HoverbikeProfile profile = def != null ? def.profile : null;
            float maxSpeed = profile != null ? profile.maxSpeed : 75f;
            float rate = profile != null ? profile.steerRate : 85f;
            float highSpeedFactor = profile != null ? profile.highSpeedSteerFactor : 0.55f;
            float share = FlatProfile.Active.testDriveSpeedShare;
            speed = maxSpeed * share;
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
