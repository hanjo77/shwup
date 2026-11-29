using System;
using NUnit.Framework;

namespace HoverRacer.Tests
{
    /// <summary>EditMode tests for the string table (Window > General > Test Runner > EditMode).</summary>
    public class LocalizationTests
    {
        [Test]
        public void EveryKey_HasATextForEveryLanguage()
        {
            int languages = Enum.GetValues(typeof(Language)).Length;
            foreach (string key in StringTable.Keys)
            {
                Assert.That(StringTable.ColumnCount(key), Is.EqualTo(languages), $"Row '{key}' has the wrong number of columns");
                foreach (Language language in Enum.GetValues(typeof(Language)))
                    Assert.That(StringTable.Lookup(key, language), Is.Not.Null.And.Not.Empty, $"'{key}' is missing for {language}");
            }
        }

        [Test]
        public void EveryLanguage_HasANativeName()
        {
            foreach (Language language in Localization.All)
                Assert.That(Localization.NativeName(language), Is.Not.EqualTo(language.ToString()).Or.EqualTo("English"),
                    $"{language} is missing in Localization.NativeName");
        }

        [Test]
        public void UnknownKey_ReturnsNull()
        {
            Assert.That(StringTable.Lookup("does.not.exist", Language.English), Is.Null);
        }

        [Test]
        public void LapPlaceholder_IsFilledIn()
        {
            Assert.That(string.Format(StringTable.Lookup("hud.lap", Language.German), 3, 4), Is.EqualTo("Runde 3/4"));
            Assert.That(string.Format(StringTable.Lookup("hud.lap", Language.English), 3, 4), Is.EqualTo("Lap 3/4"));
        }
    }
}
