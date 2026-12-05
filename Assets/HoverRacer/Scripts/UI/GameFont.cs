using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// The one font of the game. Every UI text built in code takes <see cref="Default"/>, and texts that
    /// scenes still store with Unity's built-in font (LegacyRuntime / Arial) are switched over when a scene loads,
    /// so old scenes need no rebuild. To change the game's font, replace the file at <see cref="ResourcePath"/>.
    /// Glyphs the font lacks (Cyrillic, CJK) come from Unity's OS font fallback, like before.
    /// </summary>
    public static class GameFont
    {
        /// <summary>Path below a Resources folder, without extension.</summary>
        public const string ResourcePath = "Fonts/Anton-Regular";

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
