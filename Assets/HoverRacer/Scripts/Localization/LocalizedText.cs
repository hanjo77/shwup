using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Put this next to a UI Text: it shows the text for <see cref="key"/> and updates itself
    /// whenever the language changes. Keys live in <see cref="StringTable"/>.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        [Tooltip("Key in StringTable, e.g. menu.start")]
        public string key;

        Text text;

        void OnEnable()
        {
            text = GetComponent<Text>();
            Localization.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => Localization.Changed -= Refresh;

        public void Refresh()
        {
            if (text != null && !string.IsNullOrEmpty(key)) text.text = Localization.Get(key);
        }
    }
}
