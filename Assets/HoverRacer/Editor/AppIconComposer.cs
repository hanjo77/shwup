using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Turns the transparent "Icon" render (see <see cref="IconShotRenderer"/>) into all app icon files:
    /// background picture + coloured glow around the bike + the bike itself, in the sizes and
    /// layouts each platform wants. Then assigns them in the Player Settings (<see cref="AppIconSetup"/>).
    ///
    /// Images are handled as "premultiplied" colour (colour * alpha) while scaling and blending, because
    /// averaging plain colours of half transparent edge pixels would make dark fringes.
    /// </summary>
    public static class AppIconComposer
    {
        const string IconFolder = "Assets/HoverRacer/Icons/";
        const string QuestFolder = "StoreArt/Quest/";
        const string DefaultBackground = IconFolder + "AppIcon_Adaptive_Background_1024.png";
        const int Size = 1024;

        [MenuItem("HoverRacer/App Icons/Render Shots And Build Icons")]
        public static void RenderAndBuild()
        {
            IconShotSettings s = IconShotRenderer.LoadOrCreateSettings();
            IconShotRenderer.Render(s);
            Build(s);
        }

        [MenuItem("HoverRacer/App Icons/Build Icons From Render")]
        public static void BuildFromMenu() => Build(IconShotRenderer.LoadOrCreateSettings());

        public static void Build(IconShotSettings s)
        {
            string project = Path.GetDirectoryName(Application.dataPath);
            string renderPath = Path.Combine(project, s.outputFolder, "Icon.png");
            Img subject = Load(renderPath);
            if (subject == null)
            {
                Debug.LogError("[AppIcons] " + renderPath + " is missing. Render the shots first (needs an output named 'Icon').");
                return;
            }
            string bgPath = s.iconBackground != null ? AssetDatabase.GetAssetPath(s.iconBackground) : DefaultBackground;
            Img background = Load(Path.Combine(project, bgPath));
            if (background == null)
            {
                Debug.LogError("[AppIcons] Background picture missing: " + bgPath);
                return;
            }
            // The adaptive background is written again below; keep the picture in memory before that
            background = Resample(background, Size, Size);

            Img square = Compose(background, subject, Size, s.iconScale, s);
            Save(square, project, IconFolder + "AppIcon_1024.png", opaque: true);

            Img round = Compose(background, subject, Size, s.roundIconScale, s);
            CutCircle(round);
            Save(round, project, IconFolder + "AppIcon_Round_1024.png", opaque: false);

            Save(background, project, IconFolder + "AppIcon_Adaptive_Background_1024.png", opaque: true);
            Save(Compose(null, subject, Size, s.adaptiveIconScale, s), project, IconFolder + "AppIcon_Adaptive_Foreground_1024.png", opaque: false);

            Directory.CreateDirectory(Path.Combine(project, QuestFolder));
            Save(Compose(background, subject, 512, s.questIconScale, s), project, QuestFolder + "Quest_StoreIcon_512.png", opaque: true);
            Save(Resample(background, 180, 180), project, QuestFolder + "Quest_SpatialIcon_Background_180.png", opaque: true);
            Save(Compose(null, subject, 180, s.questIconScale * 0.87f, s), project, QuestFolder + "Quest_SpatialIcon_Foreground_180.png", opaque: false);

            AssetDatabase.Refresh();
            AppIconSetup.Apply();
            Debug.Log("[AppIcons] App icons rebuilt from " + renderPath + ". Meta store icons are in " + QuestFolder);
        }

        // ---------------------------------------------------------------- composing

        /// <summary>Premultiplied RGBA image, values 0..1, rows from the bottom (like Unity textures).</summary>
        class Img
        {
            public int w, h;
            public Color[] px;
            public Img(int w, int h) { this.w = w; this.h = h; px = new Color[w * h]; }
        }

        static Img Compose(Img background, Img subject, int size, float scale, IconShotSettings s)
        {
            Img result = background != null ? Resample(background, size, size) : new Img(size, size);

            // Scale the bike and put it in the middle of a transparent canvas
            int sw = Mathf.Max(1, Mathf.RoundToInt(size * scale * subject.w / Mathf.Max(subject.w, subject.h)));
            int sh = Mathf.Max(1, Mathf.RoundToInt(size * scale * subject.h / Mathf.Max(subject.w, subject.h)));
            Img scaled = Resample(subject, sw, sh);
            var layer = new Img(size, size);
            int ox = (size - sw) / 2, oy = (size - sh) / 2;
            for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++)
            {
                int tx = x + ox, ty = y + oy;
                if (tx < 0 || ty < 0 || tx >= size || ty >= size) continue;
                layer.px[ty * size + tx] = scaled.px[y * sw + x];
            }

            // Glow = blurred outline of the bike in the glow colour, drawn below the bike
            if (s.iconGlowSize > 0f && s.iconGlowStrength > 0f)
            {
                var a = new float[size * size];
                for (int i = 0; i < a.Length; i++) a[i] = layer.px[i].a;
                int radius = Mathf.Max(1, Mathf.RoundToInt(s.iconGlowSize * size));
                for (int pass = 0; pass < 3; pass++) BoxBlur(a, size, size, radius);
                Color g = s.iconGlowColor;
                for (int i = 0; i < a.Length; i++)
                {
                    float ga = Mathf.Clamp01(a[i] * s.iconGlowStrength);
                    Over(result.px, i, new Color(g.r * ga, g.g * ga, g.b * ga, ga));
                }
            }
            for (int i = 0; i < layer.px.Length; i++) Over(result.px, i, layer.px[i]);
            return result;
        }

        /// <summary>Premultiplied "over" blend: top covers bottom by its alpha.</summary>
        static void Over(Color[] dst, int i, Color top)
        {
            Color b = dst[i];
            float k = 1f - top.a;
            dst[i] = new Color(top.r + b.r * k, top.g + b.g * k, top.b + b.b * k, top.a + b.a * k);
        }

        static void CutCircle(Img img)
        {
            float c = (img.w - 1) * 0.5f, r = img.w * 0.5f;
            for (int y = 0; y < img.h; y++)
            for (int x = 0; x < img.w; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float k = Mathf.Clamp01(r - d);  // 1 px soft edge
                img.px[y * img.w + x] *= k;
            }
        }

        /// <summary>Separable box blur (3 passes look almost like a Gaussian blur).</summary>
        static void BoxBlur(float[] a, int w, int h, int r)
        {
            var tmp = new float[a.Length];
            float n = 2 * r + 1;
            for (int y = 0; y < h; y++)
            {
                float sum = 0;
                for (int x = -r; x <= r; x++) sum += a[y * w + Mathf.Clamp(x, 0, w - 1)];
                for (int x = 0; x < w; x++)
                {
                    tmp[y * w + x] = sum / n;
                    sum += a[y * w + Mathf.Min(x + r + 1, w - 1)] - a[y * w + Mathf.Max(x - r, 0)];
                }
            }
            for (int x = 0; x < w; x++)
            {
                float sum = 0;
                for (int y = -r; y <= r; y++) sum += tmp[Mathf.Clamp(y, 0, h - 1) * w + x];
                for (int y = 0; y < h; y++)
                {
                    a[y * w + x] = sum / n;
                    sum += tmp[Mathf.Min(y + r + 1, h - 1) * w + x] - tmp[Mathf.Max(y - r, 0) * w + x];
                }
            }
        }

        /// <summary>
        /// Area resampling: every target pixel averages a grid of bilinear samples across the source area it covers,
        /// so shrinking a lot stays smooth instead of grainy.
        /// </summary>
        static Img Resample(Img src, int w, int h)
        {
            var dst = new Img(w, h);
            float sx = (float)src.w / w, sy = (float)src.h / h;
            int nx = Mathf.Clamp(Mathf.CeilToInt(sx), 1, 8), ny = Mathf.Clamp(Mathf.CeilToInt(sy), 1, 8);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color sum = Color.clear;
                for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    float u = (x + (i + 0.5f) / nx) * sx - 0.5f;
                    float v = (y + (j + 0.5f) / ny) * sy - 0.5f;
                    sum += Bilinear(src, u, v);
                }
                dst.px[y * w + x] = sum / (nx * ny);
            }
            return dst;
        }

        static Color Bilinear(Img img, float u, float v)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(u), 0, img.w - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(v), 0, img.h - 1);
            int x1 = Mathf.Min(x0 + 1, img.w - 1), y1 = Mathf.Min(y0 + 1, img.h - 1);
            float fx = Mathf.Clamp01(u - x0), fy = Mathf.Clamp01(v - y0);
            Color a = Color.Lerp(img.px[y0 * img.w + x0], img.px[y0 * img.w + x1], fx);
            Color b = Color.Lerp(img.px[y1 * img.w + x0], img.px[y1 * img.w + x1], fx);
            return Color.Lerp(a, b, fy);
        }

        // ---------------------------------------------------------------- files

        static Img Load(string path)
        {
            if (!File.Exists(path)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (!tex.LoadImage(File.ReadAllBytes(path))) { Object.DestroyImmediate(tex); return null; }
            var img = new Img(tex.width, tex.height);
            Color32[] px = tex.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                float a = px[i].a / 255f;
                img.px[i] = new Color(px[i].r / 255f * a, px[i].g / 255f * a, px[i].b / 255f * a, a);
            }
            Object.DestroyImmediate(tex);
            return img;
        }

        static void Save(Img img, string project, string relativePath, bool opaque)
        {
            var px = new Color32[img.px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = img.px[i];
                float a = opaque ? 1f : c.a;
                float k = opaque ? 1f : (a > 0.0001f ? 1f / a : 0f);  // back from premultiplied
                px[i] = new Color32(To8(c.r * k), To8(c.g * k), To8(c.b * k), To8(a));
            }
            var tex = new Texture2D(img.w, img.h, opaque ? TextureFormat.RGB24 : TextureFormat.RGBA32, false, false);
            tex.SetPixels32(px);
            tex.Apply(false);
            File.WriteAllBytes(Path.Combine(project, relativePath), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static byte To8(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
    }
}
