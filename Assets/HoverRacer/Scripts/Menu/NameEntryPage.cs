using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>
    /// "What's your name?" - a menu page with its own on-screen keyboard (VR lasers, mouse, touch), built at runtime from
    /// copies of the menu's buttons. A real keyboard works too (letters, Backspace, Enter).
    /// Opens on the very first start (<see cref="PlayerName.IsSet"/> is false) and from Options > General.
    /// </summary>
    public class NameEntryPage : MonoBehaviour
    {
        static readonly string[] Rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL-", "ZXCVBNM_" };

        Text nameText;
        MenuButton cancelButton, okButton;
        string value = "";
        bool canCancel;
        System.Action onDone;
        float blinkStart;

        /// <summary>Builds the (hidden) page into the menu canvas. <paramref name="template"/> gives the button look.</summary>
        public static NameEntryPage Create(RectTransform canvas, MenuButton template)
        {
            RectTransform page = MenuClone.Page(canvas, "Name Panel");
            var entry = page.gameObject.AddComponent<NameEntryPage>();
            entry.Build(page, template);
            page.gameObject.SetActive(false);
            return entry;
        }

        /// <summary>
        /// Starts editing (the page itself is shown by the menu). <paramref name="cancel"/> = a CANCEL button
        /// (not on the first start: a name is needed). <paramref name="done"/> runs after OK or CANCEL.
        /// </summary>
        public void Begin(bool cancel, System.Action done)
        {
            value = PlayerName.IsSet ? PlayerName.Current : "";
            canCancel = cancel;
            onDone = done;
            if (cancelButton != null) cancelButton.gameObject.SetActive(cancel);
            blinkStart = Time.unscaledTime;
            Refresh();
        }

        /// <summary>Esc / B: like CANCEL (does nothing on the first start).</summary>
        public void Back()
        {
            if (canCancel) Finish(false);
        }

        void Type(char c)
        {
            c = char.ToUpperInvariant(c);
            if (!PlayerName.IsAllowed(c) || value.Length >= PlayerName.MaxLength) return;
            if (c == ' ' && (value.Length == 0 || value[value.Length - 1] == ' ')) return;
            value += c;
            blinkStart = Time.unscaledTime;
            Refresh();
        }

        void Delete()
        {
            if (value.Length == 0) return;
            value = value.Substring(0, value.Length - 1);
            blinkStart = Time.unscaledTime;
            Refresh();
        }

        void Confirm()
        {
            if (PlayerName.Clean(value).Length == 0) return; // OK stays without effect until there is a name
            Finish(true);
        }

        void Finish(bool save)
        {
            if (save)
            {
                PlayerName.Current = value;
                OnlineSession.SetName(PlayerName.Current);
            }
            onDone?.Invoke();
        }

        void Refresh()
        {
            if (okButton != null) okButton.Selected = PlayerName.Clean(value).Length > 0;
            UpdateNameText();
        }

        void UpdateNameText()
        {
            if (nameText == null) return;
            // Blinking cursor while there is room for more letters
            bool cursor = value.Length < PlayerName.MaxLength && Mathf.Repeat(Time.unscaledTime - blinkStart, 1f) < 0.5f;
            string shown = value + (cursor ? "_" : " ");
            if (nameText.text != shown) nameText.text = shown;
        }

        void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnTextInput;
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        void OnTextInput(char c)
        {
            if (!char.IsControl(c)) Type(c); // Backspace and Enter come as keys (Update)
        }
#endif

        void Update()
        {
            UpdateNameText();
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.backspaceKey.wasPressedThisFrame) Delete();
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Confirm();
#else
            foreach (char c in Input.inputString)
            {
                if (c == '\b') Delete();
                else if (c == '\n' || c == '\r') Confirm();
                else Type(c);
            }
#endif
        }

        // ======================================================================== Building

        void Build(RectTransform page, MenuButton template)
        {
            Color cyan = new Color(0.1f, 0.9f, 1f);
            Color soft = new Color(0.75f, 0.8f, 0.95f);
            Text title = MenuClone.Label(page, "Title", new Vector2(0f, 330f), new Vector2(960f, 80f), 54, cyan);
            title.gameObject.AddComponent<LocalizedText>().key = "name.title";
            Text hint = MenuClone.Label(page, "Hint", new Vector2(0f, 275f), new Vector2(960f, 36f), 24, soft);
            hint.fontStyle = FontStyle.Normal;
            hint.gameObject.AddComponent<LocalizedText>().key = "name.hint";

            // The name on a dark field with a magenta line under it
            RectTransform field = MenuClone.Page(page, "Name Field");
            field.anchorMin = field.anchorMax = field.pivot = new Vector2(0.5f, 0.5f);
            field.sizeDelta = new Vector2(640f, 92f);
            field.anchoredPosition = new Vector2(0f, 190f);
            var bg = field.gameObject.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.04f, 0.09f, 1f);
            bg.raycastTarget = false;
            var frame = field.gameObject.AddComponent<Outline>();
            frame.effectColor = new Color(1f, 0.15f, 0.75f);
            frame.effectDistance = new Vector2(3f, -3f);
            nameText = MenuClone.Label(field, "Name", Vector2.zero, field.sizeDelta, 64, Color.white);

            // Keyboard: 4 rows of up to 10 keys, then SPACE / CANCEL / OK
            const float step = 90f;
            Vector2 keySize = new Vector2(82f, 68f);
            for (int r = 0; r < Rows.Length; r++)
            {
                float y = 85f - r * 82f;
                for (int i = 0; i < Rows[r].Length; i++)
                {
                    char c = Rows[r][i];
                    MenuClone.Button(template, page, "Key " + c, new Vector2(-405f + i * step, y), keySize, null, c.ToString(),
                                     () => Type(c));
                }
            }
            // DEL takes the last two places of the bottom letter row
            MenuClone.Button(template, page, "Key Delete", new Vector2(-405f + 8.5f * step, 85f - 3 * 82f),
                             new Vector2(step + keySize.x, keySize.y), "name.delete", null, Delete);

            float bottom = -270f;
            MenuClone.Button(template, page, "Key Space", new Vector2(-300f, bottom), new Vector2(260f, 76f), "name.space", null, () => Type(' '));
            cancelButton = MenuClone.Button(template, page, "Cancel Button", new Vector2(0f, bottom), new Vector2(240f, 76f),
                                            "name.cancel", null, () => Finish(false));
            okButton = MenuClone.Button(template, page, "OK Button", new Vector2(290f, bottom), new Vector2(260f, 76f),
                                        "name.ok", null, Confirm);
            foreach (MenuButton b in page.GetComponentsInChildren<MenuButton>(true))
                if (b.label != null)
                {
                    // Long words (e.g. Japanese) shrink to fit the small keys
                    b.label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    b.label.verticalOverflow = VerticalWrapMode.Truncate;
                    b.label.resizeTextForBestFit = true;
                    b.label.resizeTextMinSize = 16;
                    b.label.resizeTextMaxSize = Mathf.Max(16, Mathf.Min(b.label.fontSize, 40));
                }
        }
    }
}
