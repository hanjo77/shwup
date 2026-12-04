using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Assigns the app icons in Assets/HoverRacer/Icons to the Player Settings of
    /// every platform we ship on (Quest/Android, Android flat, iOS).
    ///
    /// Unity scales one big source image down to every size a platform needs, so we
    /// only keep 1024 px masters. Android "adaptive" icons have two layers: a
    /// background and a foreground that the launcher masks (circle, squircle ...)
    /// and moves slightly for a parallax effect. That is why the foreground keeps
    /// the rider and bike inside the centre ~60 % of the image.
    /// </summary>
    public static class AppIconSetup
    {
        const string Folder = "Assets/HoverRacer/Icons/";
        const string MainIcon = Folder + "AppIcon_1024.png";
        const string RoundIcon = Folder + "AppIcon_Round_1024.png";
        const string AdaptiveBackground = Folder + "AppIcon_Adaptive_Background_1024.png";
        const string AdaptiveForeground = Folder + "AppIcon_Adaptive_Foreground_1024.png";

        [MenuItem("HoverRacer/App Icons/Apply To Player Settings")]
        public static void Apply()
        {
            var main = LoadIcon(MainIcon, hasAlpha: false);
            var round = LoadIcon(RoundIcon, hasAlpha: true);
            var background = LoadIcon(AdaptiveBackground, hasAlpha: false);
            var foreground = LoadIcon(AdaptiveForeground, hasAlpha: true);
            if (main == null || round == null || background == null || foreground == null)
            {
                Debug.LogError("[AppIconSetup] Icon files missing in " + Folder);
                return;
            }

            // Default icon: used by every platform that has no own icons set.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { main }, IconKind.Any);

            int ios = AssignAll(NamedBuildTarget.iOS, _ => new[] { main });

            int android = AssignAll(NamedBuildTarget.Android, icon =>
            {
                // Adaptive icons are the only Android kind with two layers.
                // Layer 0 is the background, layer 1 the foreground.
                if (icon.maxLayerCount >= 2) return new[] { background, foreground };
                if (icon.kind.ToString().Contains("Round")) return new[] { round };
                return new[] { main };
            });

            AssetDatabase.SaveAssets();
            Debug.Log($"[AppIconSetup] Icons applied: {ios} iOS slots, {android} Android slots, plus the default icon. " +
                      "Commit ProjectSettings/ProjectSettings.asset.");
        }

        /// <summary>Fills every icon slot of every icon kind the platform supports.</summary>
        static int AssignAll(NamedBuildTarget target, System.Func<PlatformIcon, Texture2D[]> pick)
        {
            PlatformIconKind[] kinds;
            try { kinds = PlayerSettings.GetSupportedIconKinds(target); }
            catch (System.Exception e)
            {
                // Happens when the platform's build support module is not installed.
                Debug.LogWarning($"[AppIconSetup] Skipping {target.TargetName}: {e.Message}");
                return 0;
            }

            int count = 0;
            foreach (var kind in kinds)
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var icon in icons)
                {
                    var textures = pick(icon);
                    for (int layer = 0; layer < icon.maxLayerCount; layer++)
                        icon.SetTexture(layer < textures.Length ? textures[layer] : null, layer);
                    count++;
                }
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
            return count;
        }

        /// <summary>
        /// Loads an icon and makes sure it imports without compression, so the
        /// downscaled icons stay crisp.
        /// </summary>
        static Texture2D LoadIcon(string path, bool hasAlpha)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                bool dirty = importer.textureCompression != TextureImporterCompression.Uncompressed
                             || importer.mipmapEnabled
                             || importer.alphaIsTransparency != hasAlpha
                             || importer.npotScale != TextureImporterNPOTScale.None;
                if (dirty)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = hasAlpha;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
