using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Builds menu parts at runtime from copies of what the menu scene already has (same look, same colliders),
    /// so new pages (name entry, online lobby) need no rebuild of the menu scene.
    /// </summary>
    public static class MenuClone
    {
        /// <summary>
        /// A copy of <paramref name="template"/> under <paramref name="parent"/>: its Inspector wiring switched off,
        /// <paramref name="onClick"/> added, label = translated <paramref name="key"/> or the fixed <paramref name="text"/>.
        /// </summary>
        public static MenuButton Button(MenuButton template, RectTransform parent, string name, Vector2 position, Vector2 size,
                                        string key, string text, UnityAction onClick)
        {
            if (template == null) return null;
            MenuButton button = Object.Instantiate(template, parent);
            button.name = name;
            button.gameObject.SetActive(true);
            button.Selected = false;
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            DisableWiring(button);
            if (onClick != null) button.onClick.AddListener(onClick);
            SetLabel(button, key, text);
            if (button.label != null) button.label.rectTransform.sizeDelta = size;
            button.FitColliderToRect();
            return button;
        }

        /// <summary>Switches off the onClick calls set up in the Inspector (a copy would still call the original's method).</summary>
        public static void DisableWiring(MenuButton button)
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        /// <summary>Translated label (<paramref name="key"/>, follows language changes) or a fixed text.</summary>
        public static void SetLabel(MenuButton button, string key, string text)
        {
            if (button == null || button.label == null) return;
            button.label.TryGetComponent(out LocalizedText localized);
            if (key != null)
            {
                if (localized == null) localized = button.label.gameObject.AddComponent<LocalizedText>();
                localized.enabled = true;
                localized.key = key;
                localized.Refresh();
            }
            else
            {
                if (localized != null) localized.enabled = false;
                button.label.text = text ?? "";
            }
        }

        /// <summary>A plain text in the game font.</summary>
        public static Text Label(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color,
                                 TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.AddComponent<Text>();
            text.font = GameFont.Default;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>An empty page that fills <paramref name="parent"/> (like the menu scene's panels).</summary>
        public static RectTransform Page(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
    }
}
