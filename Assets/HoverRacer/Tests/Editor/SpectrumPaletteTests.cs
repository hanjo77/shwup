using NUnit.Framework;
using UnityEngine;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the ZX Spectrum colours used to paint the bikes.</summary>
    public class SpectrumPaletteTests
    {
        [TestCase(SpectrumColor.Black, 0f, 0f, 0f)]
        [TestCase(SpectrumColor.Blue, 0f, 0f, 1f)]
        [TestCase(SpectrumColor.Red, 1f, 0f, 0f)]
        [TestCase(SpectrumColor.Magenta, 1f, 0f, 1f)]
        [TestCase(SpectrumColor.Green, 0f, 1f, 0f)]
        [TestCase(SpectrumColor.Cyan, 0f, 1f, 1f)]
        [TestCase(SpectrumColor.Yellow, 1f, 1f, 0f)]
        [TestCase(SpectrumColor.White, 1f, 1f, 1f)]
        public void BrightColoursUseFullChannels(SpectrumColor color, float r, float g, float b)
        {
            Assert.AreEqual(new Color(r, g, b, 1f), SpectrumPalette.ToColor(color, true));
        }

        [Test]
        public void NormalColoursUse0xD7()
        {
            Color c = SpectrumPalette.ToColor(SpectrumColor.Cyan, false);
            Assert.AreEqual(0f, c.r);
            Assert.AreEqual(215f / 255f, c.g, 1e-6f);
            Assert.AreEqual(215f / 255f, c.b, 1e-6f);
        }

        [Test]
        public void BikeDefinitionExposesItsPaintColour()
        {
            var bike = ScriptableObject.CreateInstance<BikeDefinition>();
            bike.paintColor = SpectrumColor.Yellow;
            bike.paintBright = false;
            Assert.AreEqual(SpectrumPalette.ToColor(SpectrumColor.Yellow, false), bike.PaintColor);
            Object.DestroyImmediate(bike);
        }
    }
}
