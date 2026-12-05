using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Everything that decides how the bike + rider "photo shoot" looks: which bike, the pose, the camera,
    /// the lights and which images (sizes) to render. Edit the asset in the Inspector and press
    /// "Render Shots" (or use the menu HoverRacer > App Icons > Render Shots).
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Icon Shot Settings", fileName = "IconShotSettings")]
    public class IconShotSettings : ScriptableObject
    {
        public enum Background { Transparent, SolidColor }

        [Serializable]
        public class Output
        {
            [Tooltip("File name without extension")]
            public string name = "Shot";
            public int width = 1024;
            public int height = 1024;
            [Tooltip("How much of the image height (or width, whichever is smaller) the bike fills, 0..1")]
            [Range(0.1f, 1.2f)] public float fill = 0.85f;
            [Tooltip("Moves the bike in the image, in fractions of the image size (x right, y up). " +
                     "E.g. (-0.25, 0) leaves room for the title on the right")]
            public Vector2 offset = Vector2.zero;
            [Tooltip("Off = skip this image")]
            public bool enabled = true;
        }

        [Header("Subject")]
        [Tooltip("Bike model, paint colour and rider come from this Bike Definition")]
        public BikeDefinition bike;
        public bool showRider = true;
        [Tooltip("Upper body lean of the rider, like steering: -1 left .. +1 right")]
        [Range(-1f, 1f)] public float riderLean = 0f;
        [Tooltip("Banks the bike around its length axis (degrees, positive = to the right)")]
        [Range(-60f, 60f)] public float bankAngle = 0f;

        [Header("Camera")]
        [Tooltip("Around the bike, degrees. 0 = from the front, 90 = from the bike's right side, 180 = from behind")]
        [Range(-180f, 180f)] public float cameraYaw = -35f;
        [Tooltip("Degrees above the bike (negative = from below)")]
        [Range(-60f, 89f)] public float cameraPitch = 18f;
        [Tooltip("Vertical field of view. Small = flat 'tele' look, large = dramatic perspective")]
        [Range(5f, 90f)] public float fieldOfView = 30f;
        [Tooltip("Rolls the camera (degrees) for a more dynamic look")]
        [Range(-45f, 45f)] public float cameraRoll = 0f;

        [Header("Light")]
        public Color keyColor = new Color(1f, 0.95f, 0.9f);
        [Range(0f, 8f)] public float keyIntensity = 1.6f;
        [Tooltip("Key light direction: x = yaw, y = pitch (degrees, relative to the bike)")]
        public Vector2 keyDirection = new Vector2(-50f, 40f);
        [Tooltip("Light from behind that draws a bright outline")]
        public Color rimColor = new Color(1f, 0.25f, 0.9f);
        [Range(0f, 8f)] public float rimIntensity = 2.5f;
        public Vector2 rimDirection = new Vector2(160f, 25f);
        [Tooltip("Second rim light (e.g. cyan from the other side). Intensity 0 = off")]
        public Color rim2Color = new Color(0f, 0.9f, 1f);
        [Range(0f, 8f)] public float rim2Intensity = 1.5f;
        public Vector2 rim2Direction = new Vector2(-150f, 10f);
        [Tooltip("Soft light from all sides so the shadows are not pitch black")]
        public Color ambientColor = new Color(0.18f, 0.16f, 0.28f);

        [Header("Background")]
        public Background background = Background.Transparent;
        public Color backgroundColor = new Color(0.04f, 0.03f, 0.12f);

        [Header("App icons (HoverRacer > App Icons > Build Icons From Render)")]
        [Tooltip("Picture behind the bike on the app icons (square). Replace it with your own design if you like")]
        public Texture2D iconBackground;
        [Tooltip("Glow around the bike on the app icons, so it stands out from a dark background")]
        public Color iconGlowColor = new Color(1f, 0.27f, 0.9f);
        [Tooltip("Glow width in fractions of the icon size. 0 = no glow")]
        [Range(0f, 0.05f)] public float iconGlowSize = 0.012f;
        [Range(0f, 3f)] public float iconGlowStrength = 1.4f;
        [Tooltip("Size of the bike on the square icon (iOS, default, Android legacy), 1 = as rendered")]
        [Range(0.3f, 1.2f)] public float iconScale = 1f;
        [Tooltip("Size on the round Android icon")]
        [Range(0.3f, 1.2f)] public float roundIconScale = 0.88f;
        [Tooltip("Size on the Android adaptive foreground. Launchers cut away the outer third, keep it about 0.7 or less")]
        [Range(0.3f, 1f)] public float adaptiveIconScale = 0.68f;
        [Tooltip("Size on the Meta store icons")]
        [Range(0.3f, 1.2f)] public float questIconScale = 0.92f;

        [Header("Output")]
        [Tooltip("Renders this many times bigger and shrinks the result: smoother edges")]
        [Range(1, 4)] public int supersampling = 3;
        [Tooltip("Folder relative to the project (outside Assets, so the renders are not built into the game)")]
        public string outputFolder = "StoreArt/Renders";

        [Tooltip("One image per entry. 'Icon' is the source for HoverRacer > App Icons > Build Icons From Render. " +
                 "The Meta store sizes are filled in by default; add the title text in an image editor")]
        public List<Output> outputs = new List<Output>
        {
            new Output { name = "Icon", width = 2048, height = 2048, fill = 0.92f },
            new Output { name = "Cover_Square", width = 1440, height = 1440, fill = 0.7f, offset = new Vector2(0f, -0.08f) },
            new Output { name = "Cover_Landscape", width = 2560, height = 1440, fill = 0.8f, offset = new Vector2(-0.2f, 0f) },
            new Output { name = "Cover_Portrait", width = 1008, height = 1440, fill = 0.7f, offset = new Vector2(0f, -0.12f) },
            new Output { name = "Hero", width = 3000, height = 900, fill = 0.9f, offset = new Vector2(-0.25f, 0f) },
            new Output { name = "Mini_Landscape", width = 1080, height = 360, fill = 0.9f, offset = new Vector2(-0.25f, 0f) },
        };
    }
}
