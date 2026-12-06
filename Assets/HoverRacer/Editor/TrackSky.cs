using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Paints a panoramic sky picture (equirectangular, 2048 x 1024) for a track theme: colour gradient, sun or moon,
    /// stars, aurora or a band of clouds. It is saved as Content/Tracks/&lt;Scene&gt;/Sky.png - paint over it in any
    /// image editor if you like - and shown by a "Skybox/Panoramic" material (Sky.mat). Both are only created when missing.
    /// One texture lookup per pixel: cheap enough for Quest.
    /// </summary>
    public static class TrackSky
    {
        const int Width = 2048, Height = 1024;

        public static Material GetOrCreate(string dir, TrackTheme theme)
        {
            string matPath = dir + "/Sky.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat != null) return mat;

            string pngPath = dir + "/Sky.png";
            if (!File.Exists(pngPath)) Paint(theme, pngPath);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(pngPath) is TextureImporter importer)
            {
                importer.mipmapEnabled = false;         // mipmaps draw a seam where the picture wraps around
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            mat = new Material(Shader.Find("Skybox/Panoramic"));
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath));
            mat.SetFloat("_Exposure", 1f);
            mat.SetFloat("_Rotation", 0f);
            mat.SetFloat("_Mapping", 1f);   // latitude-longitude layout
            mat.SetFloat("_ImageType", 0f); // full 360°
            mat.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
            AssetDatabase.CreateAsset(mat, matPath);
            return mat;
        }

        /// <summary>World direction towards the sun/moon of a theme (azimuth 0 = +z, 90 = +x).</summary>
        public static Vector3 SunDirection(TrackTheme t)
        {
            float az = t.sunAzimuth * Mathf.Deg2Rad, el = t.sunElevation * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
        }

        static void Paint(TrackTheme t, string path)
        {
            var pixels = new Color[Width * Height];
            Vector3 sun = SunDirection(t);
            float sunRadius = t.sunSize;

            for (int y = 0; y < Height; y++)
            {
                // Same mapping as the Skybox/Panoramic shader: v = 1 is straight up, longitude = atan2(z, x)
                float v = (y + 0.5f) / Height;
                float polar = (1f - v) * Mathf.PI;
                float ny = Mathf.Cos(polar), ring = Mathf.Sin(polar);
                float el = Mathf.Asin(ny) * Mathf.Rad2Deg;

                for (int x = 0; x < Width; x++)
                {
                    float u = (x + 0.5f) / Width;
                    float lon = (0.5f - u) * 2f * Mathf.PI;
                    var n = new Vector3(ring * Mathf.Cos(lon), ny, ring * Mathf.Sin(lon));

                    // Gradient: horizon -> top above, horizon -> bottom below
                    Color c = el >= 0f
                        ? Color.Lerp(t.skyHorizon, t.skyTop, Mathf.Pow(el / 90f, 0.45f))
                        : Color.Lerp(t.skyHorizon, t.skyBottom, Mathf.Pow(-el / 90f, 0.35f));

                    // Stars, fading out towards the horizon
                    if (t.stars > 0f && el > 3f)
                    {
                        float h = Hash(x, y);
                        if (h < t.stars * 0.0025f)
                            c += Color.white * (0.4f + 0.6f * Hash(y, x)) * Mathf.InverseLerp(3f, 20f, el);
                    }

                    if (t.aurora && el > 0f && el < 75f) c += Aurora(lon, el);
                    if (t.clouds && el > -5f && el < 45f) c = Clouds(c, n, el, t.cloudDark, t.cloudLit);

                    // Sun or moon: soft halo, then the disc (optionally with retro stripes in the lower half)
                    if (sunRadius > 0f)
                    {
                        float angle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, sun), -1f, 1f)) * Mathf.Rad2Deg;
                        c += t.sunBottom * (0.35f * Mathf.Exp(-angle / 22f));
                        if (angle < sunRadius + 0.3f)
                        {
                            float r = Mathf.Sin(sunRadius * Mathf.Deg2Rad);
                            float k = Mathf.Clamp01((ny - (sun.y - r)) / (2f * r));
                            Color disc = Color.Lerp(t.sunBottom, t.sunTop, k);
                            float alpha = Mathf.Clamp01((sunRadius + 0.3f - angle) / 0.6f); // soft edge
                            if (t.sunStripes && el < t.sunElevation)
                            {
                                float s = (t.sunElevation - el) / sunRadius; // 0 at the centre, 1 at the bottom
                                if (Mathf.Repeat(s * 7f, 1f) < s * 0.65f) alpha = 0f;
                            }
                            c = Color.Lerp(c, disc, alpha);
                        }
                    }

                    c.a = 1f;
                    pixels[y * Width + x] = c;
                }
            }

            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.SetPixels(pixels);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>Green-to-violet curtains with a sharp lower edge that fade upwards.</summary>
        static Color Aurora(float lon, float el)
        {
            float centre = 24f + 7f * Mathf.Sin(2f * lon + 1.3f * Mathf.Sin(5f * lon));
            float d = el - centre;
            float band = Mathf.Exp(-(d * d) / (d > 0f ? 2f * 12f * 12f : 2f * 2.5f * 2.5f));
            float rays = 0.5f + 0.5f * Mathf.Sin(13f * lon + 2f * Mathf.Sin(3f * lon));
            float intensity = band * (0.3f + 0.7f * rays * rays) * 0.8f;
            Color green = new Color(0.15f, 1f, 0.6f), violet = new Color(0.6f, 0.25f, 1f);
            return Color.Lerp(green, violet, Mathf.Clamp01(d / 16f + 0.2f)) * intensity;
        }

        /// <summary>A noisy band of clouds over the horizon: <paramref name="lit"/> near the horizon, <paramref name="dark"/> higher up.</summary>
        static Color Clouds(Color c, Vector3 n, float el, Color dark, Color lit)
        {
            float noise = Fbm(n * 3.5f + new Vector3(0f, n.y * 6f, 0f));
            float density = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.78f, noise)) * Mathf.Exp(-Mathf.Max(el, 0f) / 16f);
            float glow = Mathf.Exp(-Mathf.Max(el, 0f) / 5f);
            Color cloud = Color.Lerp(dark, lit, glow * 0.8f);
            return Color.Lerp(c, cloud, density * 0.85f);
        }

        // ------------------------------------------------------------------ Noise helpers

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f;
            }
        }

        static float Hash3(int x, int y, int z) => Hash(x * 31 + z * 7919, y * 17 - z * 104729);

        static float ValueNoise(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = p.x - x, fy = p.y - y, fz = p.z - z;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float Lerp3(int dz) =>
                Mathf.Lerp(Mathf.Lerp(Hash3(x, y, z + dz), Hash3(x + 1, y, z + dz), fx),
                           Mathf.Lerp(Hash3(x, y + 1, z + dz), Hash3(x + 1, y + 1, z + dz), fx), fy);
            return Mathf.Lerp(Lerp3(0), Lerp3(1), fz);
        }

        static float Fbm(Vector3 p)
        {
            float sum = 0f, amp = 0.5f;
            for (int i = 0; i < 4; i++) { sum += ValueNoise(p) * amp; p *= 2.03f; amp *= 0.5f; }
            return sum / 0.9375f;
        }
    }
}
