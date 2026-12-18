using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// The one font of the game. Every UI text built in code takes <see cref="Default"/>, and texts that
    /// scenes still store with Unity's built-in font (LegacyRuntime / Arial) are switched over when a scene loads,
    /// so old scenes need no rebuild. To change the game's font, replace the file at <see cref="ResourcePath"/>.
    /// Glyphs the font lacks come from fallback fonts next to it: Japanese, Chinese and Korean from small Noto subsets
    /// (HoverRacerCJK-JP/SC/KR), Cyrillic from Oswald (HoverRacerCyrillic). They are built by
    /// Tools/Fonts/build_fallback_fonts.py and listed as "Font References To Include" in Anton's import settings,
    /// so they also work in WebGL, which cannot see the OS fonts.
    /// </summary>
    public static class GameFont
    {
        /// <summary>Path below a Resources folder, without extension.</summary>
        public const string ResourcePath = "Fonts/Anton-Regular";

        /// <summary>Family names of the CJK fallback fonts (same as in Anton-Regular.ttf.meta and build_fallback_fonts.py).</summary>
        public const string CjkJapanese = "HoverRacer CJK JP";
        public const string CjkChinese = "HoverRacer CJK SC";
        public const string CjkKorean = "HoverRacer CJK KR";

        static readonly string[] CjkFonts = { CjkJapanese, CjkChinese, CjkKorean };

        static Font font;

        /// <summary>Game font, or Unity's built-in font if the file is missing.</summary>
        public static Font Default
        {
            get
            {
                if (font == null)
                {
                    font = Resources.Load<Font>(ResourcePath);
                    if (font == null) font = Builtin;
                }
                return font;
            }
        }

        public static Font Builtin => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>
        /// Japanese and Chinese share many characters (Han unification) but draw some of them differently.
        /// All three CJK fonts are fallbacks, and the first one that has a character wins, so the font of the
        /// current language goes first. Runs before the first scene so the first texts already use the right order.
        /// Glyphs Unity has already cached keep their old look until the font texture is rebuilt.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitFallbacks()
        {
            ApplyFallbackOrder();
            Localization.Changed -= ApplyFallbackOrder;
            Localization.Changed += ApplyFallbackOrder;
        }

        /// <summary>The CJK fallback font names, the one of <paramref name="language"/> first.</summary>
        public static string[] CjkFallbackOrder(Language language)
        {
            string first = language switch
            {
                Language.Chinese => CjkChinese,
                Language.Korean => CjkKorean,
                _ => CjkJapanese
            };
            var order = new System.Collections.Generic.List<string> { first };
            foreach (string name in CjkFonts)
                if (name != first) order.Add(name);
            return order.ToArray();
        }

        static void ApplyFallbackOrder()
        {
            Font f = Default;
            if (f == null || f == Builtin) return;
            // Keep the font's own name and the Cyrillic fallback, then the CJK fonts in language order
            var names = new System.Collections.Generic.List<string>();
            foreach (string name in f.fontNames)
                if (System.Array.IndexOf(CjkFonts, name) < 0) names.Add(name);
            names.AddRange(CjkFallbackOrder(Localization.Current));
            f.fontNames = names.ToArray();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) ApplyTo(SceneManager.GetSceneAt(i));
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyTo(scene);

        /// <summary>Gives every text of the scene that uses the built-in font (or none) the game font.</summary>
        public static void ApplyTo(Scene scene)
        {
            if (!scene.isLoaded) return;
            Font target = Default;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Text text in root.GetComponentsInChildren<Text>(true))
                    if (IsBuiltin(text.font)) text.font = target;
        }

        static bool IsBuiltin(Font f) => f == null || f.name == "LegacyRuntime" || f.name == "Arial";
    }
}
