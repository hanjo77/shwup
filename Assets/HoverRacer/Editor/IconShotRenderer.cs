using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Renders the bike + rider in high resolution, e.g. for the app icon and the store covers.
    ///
    /// How it works: the bike is put into a hidden "preview scene" (an extra scene that is never saved and
    /// never shown in the Hierarchy), together with its own camera and lights. The camera renders into a
    /// RenderTexture several times bigger than the image (supersampling) which is then shrunk: smoother edges.
    ///
    /// Transparent background: the camera renders the shot twice, once on black and once on white.
    /// Where the bike is solid both images are equal, where there is nothing they differ completely.
    /// From the difference we get the alpha - this works no matter how the render pipeline treats alpha.
    /// </summary>
    public static class IconShotRenderer
    {
        const string SettingsPath = "Assets/HoverRacer/Icons/IconShotSettings.asset";
        const int MaxRenderSize = 8192;

        [MenuItem("HoverRacer/App Icons/Edit Shot Settings")]
        public static void SelectSettings()
        {
            Selection.activeObject = LoadOrCreateSettings();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        [MenuItem("HoverRacer/App Icons/Render Shots")]
        public static void RenderFromMenu()
        {
            Render(LoadOrCreateSettings());
        }

        public static IconShotSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<IconShotSettings>(SettingsPath);
            if (settings != null) return settings;
            settings = ScriptableObject.CreateInstance<IconShotSettings>();
            settings.bike = FindDefaultBike();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[IconShot] Created " + SettingsPath + " - adjust it in the Inspector, then render again.");
            return settings;
        }

        /// <summary>Renders every enabled output of <paramref name="s"/> and returns the written files.</summary>
        public static List<string> Render(IconShotSettings s)
        {
            var written = new List<string>();
            if (s == null || s.bike == null || s.bike.modelPrefab == null)
            {
                Debug.LogError("[IconShot] Pick a Bike Definition with a model in the Icon Shot Settings.");
                return written;
            }

            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                Transform subject = BuildSubject(s, scene, out Bounds bounds);
                Camera cam = BuildCameraAndLights(s, scene);
                string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), s.outputFolder);
                Directory.CreateDirectory(folder);

                foreach (IconShotSettings.Output o in s.outputs)
                {
                    if (o == null || !o.enabled || o.width <= 0 || o.height <= 0) continue;
                    EditorUtility.DisplayProgressBar("Icon Shots", o.name, 0.5f);
                    Frame(cam, s, o, bounds);
                    Texture2D image = RenderImage(cam, s, o);
                    string path = Path.Combine(folder, o.name + ".png");
                    File.WriteAllBytes(path, image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                    written.Add(path);
                }
                Debug.Log("[IconShot] Rendered " + written.Count + " images to " + folder);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorSceneManager.ClosePreviewScene(scene);
            }
            return written;
        }

        // ---------------------------------------------------------------- scene setup

        static Transform BuildSubject(IconShotSettings s, Scene scene, out Bounds bounds)
        {
            var root = new GameObject("Icon Bike");
            SceneManager.MoveGameObjectToScene(root, scene);
            // The bank (lean) goes onto a child, like HoverbikeController's "Visual": the rider leans with it
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            visual.localRotation = Quaternion.Euler(0f, 0f, -s.bankAngle);

            BikeDefinition.ShowModel(visual, s.bike.modelPrefab, s.bike.PaintColor);
            if (s.showRider && s.bike.rider != null)
            {
                RiderRig rig = BikeDefinition.ShowRider(visual, s.bike.rider, s.bike);
                if (rig != null) rig.PoseStill(s.riderLean);
            }

            // Always the most detailed model, however small the bike is in the image
            foreach (LODGroup lod in root.GetComponentsInChildren<LODGroup>(true)) lod.ForceLOD(0);

            bounds = new Bounds(root.transform.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (IsHiddenLod(r)) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return root.transform;
        }

        /// <summary>True for renderers of LOD1, LOD2 ... (they would make the bounds too big if they differ).</summary>
        static bool IsHiddenLod(Renderer r)
        {
            LODGroup group = r.GetComponentInParent<LODGroup>();
            if (group == null) return false;
            LOD[] lods = group.GetLODs();
            for (int i = 1; i < lods.Length; i++)
                foreach (Renderer lr in lods[i].renderers)
                    if (lr == r) return true;
            return false;
        }

        static Camera BuildCameraAndLights(IconShotSettings s, Scene scene)
        {
            var camGo = new GameObject("Icon Camera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            Camera cam = camGo.AddComponent<Camera>();
            cam.scene = scene;            // render only the preview scene
            cam.enabled = false;          // we call Render() ourselves
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = s.fieldOfView;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 1000f;
            cam.allowHDR = false;
            cam.allowMSAA = false;

            AddLight(scene, "Key", s.keyColor, s.keyIntensity, s.keyDirection);
            AddLight(scene, "Rim", s.rimColor, s.rimIntensity, s.rimDirection);
            AddLight(scene, "Rim 2", s.rim2Color, s.rim2Intensity, s.rim2Direction);
            // Preview scenes have no ambient light of their own: two soft opposite lights stand in for it
            AddLight(scene, "Fill Up", s.ambientColor, 1f, new Vector2(s.cameraYaw, 60f));
            AddLight(scene, "Fill Down", s.ambientColor, 0.6f, new Vector2(s.cameraYaw + 180f, -60f));
            return cam;
        }

        static void AddLight(Scene scene, string name, Color color, float intensity, Vector2 yawPitch)
        {
            if (intensity <= 0f) return;
            var go = new GameObject(name + " Light");
            SceneManager.MoveGameObjectToScene(go, scene);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            // The light comes FROM yaw/pitch, so it shines in the opposite direction
            go.transform.rotation = Quaternion.LookRotation(-Direction(yawPitch.x, yawPitch.y));
        }

        /// <summary>Unit vector pointing from the bike towards yaw/pitch (0/0 = in front of the bike, +Z).</summary>
        static Vector3 Direction(float yaw, float pitch) => Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;

        // ---------------------------------------------------------------- framing

        /// <summary>
        /// Puts the camera on the yaw/pitch direction and finds the distance at which the bike fills
        /// <c>o.fill</c> of the image, then slides the camera sideways until the bike sits at <c>o.offset</c>.
        /// </summary>
        static void Frame(Camera cam, IconShotSettings s, IconShotSettings.Output o, Bounds b)
        {
            cam.aspect = (float)o.width / o.height;
            Vector3 toCam = Direction(s.cameraYaw, s.cameraPitch);
            Quaternion look = Quaternion.LookRotation(-toCam) * Quaternion.Euler(0f, 0f, s.cameraRoll);
            cam.transform.rotation = look;

            Vector3[] corners = Corners(b);
            Vector3 target = b.center;
            float minSide = Mathf.Min(o.width, o.height);

            // Distance: binary search, bigger distance = smaller bike
            float lo = 0.05f, hi = 500f;
            for (int i = 0; i < 40; i++)
            {
                float d = (lo + hi) * 0.5f;
                cam.transform.position = target + toCam * d;
                Rect r = ScreenRect(cam, corners);
                float size = Mathf.Max(r.width * 0.5f * o.width, r.height * 0.5f * o.height) / minSide;
                if (size > o.fill) lo = d; else hi = d;
            }

            // Centre + offset: move the camera sideways (perspective makes this slightly non-linear, so repeat)
            for (int i = 0; i < 6; i++)
            {
                Rect r = ScreenRect(cam, corners);
                Vector2 want = new Vector2(o.offset.x * 2f, o.offset.y * 2f);  // viewport -1..1
                Vector2 err = r.center - want;
                float depth = Vector3.Dot(target - cam.transform.position, cam.transform.forward);
                float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                cam.transform.position += cam.transform.right * (err.x * depth * tanV * cam.aspect)
                                        + cam.transform.up * (err.y * depth * tanV);
            }
        }

        static Vector3[] Corners(Bounds b)
        {
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++)
                c[i] = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            return c;
        }

        /// <summary>Rectangle around the points in viewport coordinates from -1 to 1.</summary>
        static Rect ScreenRect(Camera cam, Vector3[] points)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            foreach (Vector3 p in points)
            {
                Vector3 v = cam.WorldToViewportPoint(p);
                float x = v.x * 2f - 1f, y = v.y * 2f - 1f;
                xMin = Mathf.Min(xMin, x); xMax = Mathf.Max(xMax, x);
                yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y);
            }
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        // ---------------------------------------------------------------- rendering

        static Texture2D RenderImage(Camera cam, IconShotSettings s, IconShotSettings.Output o)
        {
            int ss = Mathf.Max(1, s.supersampling);
            while (ss > 1 && Mathf.Max(o.width, o.height) * ss > MaxRenderSize) ss--;
            int w = o.width * ss, h = o.height * ss;

            if (s.background == IconShotSettings.Background.SolidColor)
            {
                Color32[] px = Grab(cam, w, h, s.backgroundColor);
                return Shrink(px, null, w, h, ss);
            }

            Color32[] onBlack = Grab(cam, w, h, Color.black);
            Color32[] onWhite = Grab(cam, w, h, Color.white);
            var alpha = new float[onBlack.Length];
            for (int i = 0; i < alpha.Length; i++)
            {
                // white - black = (1 - alpha) for every channel; average the three for less noise
                float diff = (onWhite[i].r - onBlack[i].r + onWhite[i].g - onBlack[i].g + onWhite[i].b - onBlack[i].b) / (3f * 255f);
                alpha[i] = Mathf.Clamp01(1f - diff);
            }
            return Shrink(onBlack, alpha, w, h, ss);
        }

        static Color32[] Grab(Camera cam, int w, int h, Color background)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.backgroundColor = background;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                tex.Apply(false);
                Color32[] px = tex.GetPixels32();
                Object.DestroyImmediate(tex);
                return px;
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>
        /// Averages ss x ss pixels into one. With <paramref name="alpha"/> the colours are "premultiplied"
        /// (rendered on black = colour * alpha), so we average them and divide by the averaged alpha at the end:
        /// this keeps the edges free of dark fringes.
        /// </summary>
        static Texture2D Shrink(Color32[] src, float[] alpha, int w, int h, int ss)
        {
            int ow = w / ss, oh = h / ss;
            var dst = new Color32[ow * oh];
            float n = ss * ss;
            for (int y = 0; y < oh; y++)
            for (int x = 0; x < ow; x++)
            {
                float r = 0, g = 0, b = 0, a = 0;
                for (int dy = 0; dy < ss; dy++)
                {
                    int row = (y * ss + dy) * w + x * ss;
                    for (int dx = 0; dx < ss; dx++)
                    {
                        Color32 c = src[row + dx];
                        r += c.r; g += c.g; b += c.b;
                        a += alpha != null ? alpha[row + dx] : 1f;
                    }
                }
                a /= n;
                float k = alpha != null ? (a > 0.001f ? 1f / (n * a) : 0f) : 1f / n;
                dst[y * ow + x] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(r * k), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(g * k), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(b * k), 0, 255),
                    (byte)Mathf.RoundToInt(a * 255f));
            }
            var tex = new Texture2D(ow, oh, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(dst);
            tex.Apply(false);
            return tex;
        }

        static BikeDefinition FindDefaultBike()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:BikeDefinition"))
            {
                var bike = AssetDatabase.LoadAssetAtPath<BikeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (bike != null && bike.modelPrefab != null && bike.rider != null) return bike;
            }
            return null;
        }
    }
}
