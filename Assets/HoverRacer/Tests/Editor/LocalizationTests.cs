using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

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

        /// <summary>
        /// Japanese, Chinese and Korean glyphs come from small subset fonts that contain only the characters our
        /// texts use. If this fails, a text got new characters: run Tools/Fonts/build_cjk_fonts.py (see its header).
        /// </summary>
        [Test]
        public void CjkCharacters_AreInTheFallbackFonts()
        {
            string listPath = Path.Combine(Application.dataPath, "..", "Tools", "Fonts", "cjk_characters.txt");
            var covered = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(listPath))
                if (line.Length > 3) covered[line.Substring(0, 2)] = line.Substring(3);

            foreach (Language language in new[] { Language.Japanese, Language.Chinese, Language.Korean })
            {
                string code = Localization.Code(language);
                Assert.That(covered.ContainsKey(code), $"cjk_characters.txt has no line for '{code}'");
                var texts = new List<string> { Localization.NativeName(language) };
                foreach (string key in StringTable.Keys) texts.Add(StringTable.Lookup(key, language));
                foreach (string text in texts)
                    foreach (char c in text)
                        if (c >= 0x2E80 && covered[code].IndexOf(c) < 0)
                            Assert.Fail($"'{c}' in \"{text}\" ({code}) is not in the CJK font - run Tools/Fonts/build_cjk_fonts.py");
            }
        }

        [Test]
        public void CjkFallbackOrder_PutsTheCurrentLanguageFirst()
        {
            Assert.That(GameFont.CjkFallbackOrder(Language.Chinese)[0], Is.EqualTo(GameFont.CjkChinese));
            Assert.That(GameFont.CjkFallbackOrder(Language.Korean)[0], Is.EqualTo(GameFont.CjkKorean));
            Assert.That(GameFont.CjkFallbackOrder(Language.English)[0], Is.EqualTo(GameFont.CjkJapanese));
            Assert.That(GameFont.CjkFallbackOrder(Language.Japanese), Has.Length.EqualTo(3).And.Unique);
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
