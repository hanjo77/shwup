using UnityEngine;

namespace HoverRacer
{
    /// <summary>The eight colours of the ZX Spectrum, in the order of its colour numbers 0-7.</summary>
    public enum SpectrumColor { Black, Blue, Red, Magenta, Green, Cyan, Yellow, White }

    /// <summary>
    /// The ZX Spectrum palette. Each colour number is three bits (green, red, blue); every colour exists
    /// in a normal (about 84 % = 0xD7) and a BRIGHT (100 %) version, so there are 15 different colours.
    /// </summary>
    public static class SpectrumPalette
    {
        /// <summary>Channel value of the normal (not BRIGHT) colours: 0xD7 / 0xFF.</summary>
        public const float NormalLevel = 0xD7 / 255f;

        public static Color ToColor(SpectrumColor color, bool bright)
        {
            int n = (int)color;
            float level = bright ? 1f : NormalLevel;
            // Spectrum colour number: bit 0 = blue, bit 1 = red, bit 2 = green
            return new Color((n & 2) != 0 ? level : 0f, (n & 4) != 0 ? level : 0f, (n & 1) != 0 ? level : 0f, 1f);
        }
    }
}
