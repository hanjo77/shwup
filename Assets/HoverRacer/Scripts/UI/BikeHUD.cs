using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Race display. Desktop and Quest use the screen layout (BikeHUD.Screen.cs): info in the four corners and
    /// the extra slot at the top, on a screen overlay (desktop) or on a panel fixed in front of the bike (VR).
    /// Phones get their own screen layout around the on-screen buttons. With screenLayout off, the old compact cockpit display is used.
    /// </summary>
    public partial class BikeHUD : MonoBehaviour
    {
        public HoverbikeController bike;
        public RaceManager race;
        public BikeInput input;
        public Text speedText;
        public Text infoText;

        [Header("Screen layout (desktop and Quest)")]
        [Tooltip("Info in the screen corners (design hud.png; phones: their own layout around the buttons). Off = old compact cockpit display.")]
        public bool screenLayout = true;
        [Tooltip("VR: distance of the HUD panel in front of the eyes (m)")]
        [Range(0.8f, 4f)] public float vrDistance = 1.6f;
        [Tooltip("VR: width of the HUD panel (m). Width / distance sets how far out the corners are (1.5 / 1.6 = about 50 degrees)")]
        [Range(0.5f, 4f)] public float vrWidth = 1.5f;
        [Tooltip("VR: how far the panel centre sits below eye height (m)")]
        [Range(-0.5f, 0.5f)] public float vrDrop = 0.05f;
        [Tooltip("Seconds the control hints stay at the bottom after the start (0 = never shown)")]
        [Min(0f)] public float hintSeconds = 12f;
        [Tooltip("Bars behind speed and energy: length from the icon (design pixels)")]
        [Range(100f, 800f)] public float barLength = 410f;
        [Range(10f, 100f)] public float barHeight = 64f;
        [Tooltip("Space between an icon and the start of its bar")]
        [Range(0f, 60f)] public float barGap = 18f;
        [Tooltip("Phone portrait: height of the speed / energy row above the bottom edge (above the buttons)")]
        public float phoneValueRowPortrait = 680f;
        [Tooltip("Phone landscape: height of the speed / energy row above the bottom edge")]
        public float phoneValueRowLandscape = 150f;
        [Tooltip("Phone landscape: length of each bar")]
        [Range(100f, 800f)] public float phoneBarLengthLandscape = 400f;
        [Tooltip("Opacity of a full block (the value text stays readable on top)")]
        [Range(0.1f, 1f)] public float barOpacity = 0.6f;
        [Tooltip("Screen layout: size of the current lap / position number compared with the \"/ total\" after it (no \"Lap:\" label)")]
        [Range(1f, 2.5f)] public float currentNumberScale = 1.6f;
        [Tooltip("Screen layout: colour of the current place number for 1st, 2nd and 3rd (4th and later stay white)")]
        public Color[] podiumColors =
        {
            new Color(1f, 0.82f, 0.2f),   // gold
            new Color(0.8f, 0.84f, 0.9f), // silver
            new Color(0.85f, 0.5f, 0.25f) // bronze
        };
        [Tooltip("Colour of the first block (empty end)")]
        public Color barStart = new Color(1f, 0.1f, 0.1f);
        [Tooltip("Colour of the last block (full end); the blocks between run through the hues from start to end")]
        public Color barEnd = new Color(0.1f, 0.95f, 0.2f);

        [Header("Energy bar (built automatically when empty)")]
        [Tooltip("Segments from left to right")]
        public Image[] energySegments;
        public Text energyLabel;
        [Tooltip("Above 50 %")]
        public Color energyHigh = new Color(0.1f, 0.95f, 0.6f);
        [Tooltip("25 - 50 %")]
        public Color energyMid = new Color(1f, 0.85f, 0.1f);
        [Tooltip("Below 25 % (blinks)")]
        public Color energyLow = new Color(1f, 0.1f, 0.2f);
        public Color energyEmpty = new Color(1f, 1f, 1f, 0.12f);
        [Tooltip("Number of segments when the bar is built automatically")]
        [Range(5, 20)] public int segmentCount = 10;

        [Header("Extra slot (built automatically)")]
        [Tooltip("Button hints next to the icon of the held extra")]
        public Text itemText;
        [Tooltip("Also write the name of the held extra next to its icon (e.g. while learning the icons)")]
        public bool showItemNames;
        [Tooltip("Centre of the hexagon slot of the held extra (canvas units)")]
        public Vector2 slotPosition = new Vector2(-205f, 222f);
        [Min(16f)] public float slotSize = 72f;
        [Tooltip("Centre of the rightmost timer of a running effect; more timers line up to the left")]
        public Vector2 effectPosition = new Vector2(215f, 222f);
        [Min(16f)] public float effectSize = 54f;
        [Tooltip("How fast the icon flicks through the extras while the pad's roulette runs (icons per second)")]
        [Min(1f)] public float rouletteRate = 12f;

        /// <summary>Icon with a timer ring for a running Turbo / Shield / Autopilot.</summary>
        class EffectBadge
        {
            public RectTransform rect;
            public Image back, ring, icon;
        }

        Image slotFrame, slotIcon, lockRing;
        bool itemSlotHidden;
        readonly EffectBadge[] badges = new EffectBadge[3];

        readonly System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
        readonly System.Text.StringBuilder itemSb = new System.Text.StringBuilder(128);
        int shownEnergy = -1;

        /// <summary>
        /// 0 = hidden, 1 = fully shown. Used by the <see cref="IntroFlyover"/> to hide the HUD while the track name is up
        /// and fade it in afterwards. Applied in LateUpdate through a CanvasGroup on the HUD's root.
        /// </summary>
        public float Visibility { get; set; } = 1f;

        CanvasGroup visibilityGroup;

        void LateUpdate()
        {
            if (visibilityGroup == null)
            {
                if (Visibility >= 1f) return; // nothing to do until someone hides the HUD
                // Phone: the screen layout lives on its own screen canvas, desktop/VR below this canvas
                GameObject root = screenRoot != null ? screenRoot.gameObject : gameObject;
                if (!root.TryGetComponent(out visibilityGroup)) visibilityGroup = root.AddComponent<CanvasGroup>();
            }
            visibilityGroup.alpha = Mathf.Clamp01(Visibility);
        }

        void Start()
        {
            if (TestDriveMode.Active)
            {
                // Test drive: no race info, only the steering options (TestDriveOverlay)
                if (TryGetComponent(out Canvas canvas)) canvas.enabled = false;
                if (speedText != null) speedText.gameObject.SetActive(false);
                if (infoText != null) infoText.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            if (UseScreenLayout)
            {
                BuildScreenLayout();
                return;
            }
            if (bike != null && bike.Energy != null && (energySegments == null || energySegments.Length == 0))
                BuildEnergyBar();
            if (bike != null && bike.Items != null)
                BuildItemSlot(transform, slotPosition, slotSize, effectPosition, effectSize, -1f);
        }

        void Update()
        {
            if (bike == null) return;
            if (screenRoot != null)
            {
                UpdateScreenLayout();
                return;
            }
            UpdateEnergyBar();
            UpdateItem();

            if (speedText != null)
                speedText.text = $"{bike.SpeedKmh:0}<size=28> km/h</size>";

            if (infoText == null) return;
            sb.Clear();
            if (bike.Energy != null && bike.Energy.IsFailed && Blink(4f))
                sb.Append("<color=#FF1A33><b>").Append(Localization.Get("hud.failure")).Append("</b></color>\n");
            if (SeekerMissile.IncomingFor(bike) > 0 && Blink(5f))
                sb.Append("<color=#FF1A33><b>").Append(Localization.Get("hud.missile.warning")).Append("</b></color>\n");
            if (race != null && race.WrongWay && Blink(3f))
                sb.Append("<color=#FF1A33><b>").Append(Localization.Get("hud.wrongway")).Append("</b></color>\n");
            if (race != null)
            {
                // Texts come from the StringTable, so they follow the language chosen in the options
                sb.AppendFormat(Localization.Get("hud.lap"), Mathf.Min(race.Lap, race.TotalLaps), race.TotalLaps).Append("   ");
                if (race.RacerCount > 1)
                    sb.AppendFormat(Localization.Get("hud.position"), race.Position, race.RacerCount).Append("   ");
                sb.Append(Format(race.CurrentLapTime)).Append('\n');
                sb.Append(Localization.Get("hud.last")).Append(' ').Append(Format(race.LastLapTime))
                  .Append("   ").Append(Localization.Get("hud.best")).Append(' ').Append(Format(race.BestLapTime)).Append('\n');
            }
            if (input != null) sb.Append(LeanBar(input.LeanRaw, input.Steer)).Append('\n');
            if (CadenceSensor.Enabled && CadenceSensor.Instance.IsDriving)
                sb.AppendFormat(Localization.Get("hud.cadence"), Mathf.RoundToInt(CadenceSensor.Instance.Rpm)).Append('\n');
            if (!FlatMode.IsActive) // phones have their own on-screen buttons, no key hints
                sb.Append("<size=20>")
                  .Append(Localization.Get(XRSettings.isDeviceActive ? "hud.hint.vr" : "hud.hint.desktop"))
                  .Append("</size>");
            infoText.text = sb.ToString();
        }

        static bool Blink(float hz) => Mathf.Repeat(Time.time * hz, 1f) < 0.5f;

        void UpdateEnergyBar()
        {
            BikeEnergy energy = bike.Energy;
            if (energy == null || energySegments == null || energySegments.Length == 0) return;

            float fraction = energy.Fraction;
            Color lit = fraction > 0.5f ? energyHigh : fraction > 0.25f ? energyMid : energyLow;
            bool dark = (fraction <= 0.25f || energy.IsFailed) && !Blink(3f); // low energy blinks
            int n = energySegments.Length;
            for (int i = 0; i < n; i++)
            {
                if (energySegments[i] == null) continue;
                // Partly filled last segment: dimmer instead of cut, easier to read at a glance
                float fill = Mathf.Clamp01(fraction * n - i);
                energySegments[i].color = fill <= 0f || dark ? energyEmpty : Color.Lerp(energyEmpty, lit, 0.35f + 0.65f * fill);
            }

            int percent = Mathf.CeilToInt(fraction * 100f);
            if (energyLabel != null && percent != shownEnergy)
            {
                shownEnergy = percent;
                energyLabel.text = Localization.Format("hud.energy", percent);
            }
        }

        void UpdateItem()
        {
            ItemHolder items = bike.Items;
            if (items == null) return;

            // After the finish the extra is no use any more, and its slot would sit behind the result trophy
            bool raceOver = race != null && race.Finished;
            if (raceOver != itemSlotHidden)
            {
                itemSlotHidden = raceOver;
                if (slotFrame != null) slotFrame.gameObject.SetActive(!raceOver);
                if (itemText != null) itemText.gameObject.SetActive(!raceOver);
                if (raceOver)
                    foreach (EffectBadge b in badges)
                        if (b != null) b.rect.gameObject.SetActive(false);
            }
            if (raceOver) return;

            ItemDefinition held = items.Held;
            bool hasItem = held != null;
            itemSb.Clear();
            // Phone: no slot here, the hexagon button of FlatControls shows the extra
            if (slotFrame != null)
            {
                if (hasItem)
                {
                    if (items.RouletteTimeLeft > 0f)
                    {
                        // Slot machine: flick through the extras until the pad's roulette stops
                        ItemType[] types = ItemDefinition.ImplementedTypes;
                        ItemType t = types[(int)(Time.time * rouletteRate) % types.Length];
                        SetIcon(slotIcon, t == held.type ? ItemIcons.For(held) : ItemIcons.For(t), ItemDefinition.DefaultColor(t));
                        slotFrame.color = Color.Lerp(SlotIdle, Color.white, 0.5f);
                    }
                    else
                    {
                        SetIcon(slotIcon, ItemIcons.For(held), held.color);
                        slotFrame.color = held.color;
                        if (!items.CanUse) slotFrame.color = Color.Lerp(SlotIdle, held.color, 0.4f); // missile without lock (when it needs one)
                        string name = showItemNames ? Colored(held) : "";
                        string key = FlatMode.IsActive ? "hud.item.flat" : XRSettings.isDeviceActive ? "hud.item.vr" : "hud.item.desktop";
                        itemSb.Append(Localization.Format(key, name, Mathf.RoundToInt(held.energyValue)).TrimStart());
                    }
                }
                else slotFrame.color = SlotIdle;
            }
            if (slotIcon != null && slotIcon.gameObject.activeSelf != hasItem) slotIcon.gameObject.SetActive(hasItem);
            ItemIcons.UpdateLockRing(lockRing, items.LockTarget != null, hasItem ? held.color : Color.white);
            if (itemText != null) itemText.text = itemSb.ToString();

            int n = 0;
            n = ShowEffect(n, items.ActiveTurbo, items.TurboTimeLeft);
            n = ShowEffect(n, items.ActiveShield, items.ShieldTimeLeft);
            n = ShowEffect(n, items.ActiveAutopilot, items.AutopilotTimeLeft);
            for (int i = n; i < badges.Length; i++)
                if (badges[i] != null && badges[i].rect.gameObject.activeSelf) badges[i].rect.gameObject.SetActive(false);
        }

        static readonly Color SlotIdle = new Color(0.55f, 0.5f, 0.85f, 0.35f);

        /// <summary>Fills the next free timer badge (from the right) and returns the next index.</summary>
        int ShowEffect(int index, ItemDefinition item, float timeLeft)
        {
            if (item == null || timeLeft <= 0f || index >= badges.Length || badges[index] == null) return index;
            EffectBadge b = badges[index];
            if (!b.rect.gameObject.activeSelf) b.rect.gameObject.SetActive(true);
            Color c = item.color;
            b.back.color = new Color(c.r, c.g, c.b, 0.25f);
            b.ring.color = c;
            b.ring.fillAmount = item.duration > 0f ? Mathf.Clamp01(timeLeft / item.duration) : 1f;
            // The last second blinks, like the shield bubble
            SetIcon(b.icon, ItemIcons.For(item), timeLeft < 1f && !Blink(6f) ? new Color(c.r, c.g, c.b, 0.25f) : c);
            return index + 1;
        }

        static void SetIcon(Image image, Sprite sprite, Color color)
        {
            if (image.sprite != sprite) image.sprite = sprite;
            image.color = color;
        }

        static string Colored(ItemDefinition item) =>
            "<color=#" + ColorUtility.ToHtmlStringRGB(item.color) + "><b>" + Localization.Get(item.NameKey) + "</b></color>";

        /// <summary>Hexagon slot with the icon of the held extra, button hints to its right, effect timers on the right side.</summary>
        /// <param name="effectStep">-1: further timers line up to the left of the first one, +1: to the right</param>
        void BuildItemSlot(Transform parent, Vector2 slotPosition, float slotSize, Vector2 effectPosition, float effectSize, float effectStep)
        {
            if (slotFrame != null) return;
            slotFrame = MakeImage("Extra Slot", parent, slotPosition, slotSize, ItemIcons.Slot);
            slotFrame.color = SlotIdle;
            // The hexagon art leaves room for the glow; the glyph fills about 70 % of the frame
            slotIcon = MakeImage("Extra Icon", slotFrame.transform, Vector2.zero, slotSize * 0.72f, null);
            slotIcon.gameObject.SetActive(false);
            lockRing = ItemIcons.MakeLockRing(slotFrame.transform, slotSize * 0.9f);

            if (itemText == null)
            {
                itemText = MakeLabel("Extra Hints", new Vector2(slotPosition.x + slotSize * 0.6f, slotPosition.y), 21, Color.white);
                var rt = itemText.rectTransform;
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(300f, 34f);
                itemText.alignment = TextAnchor.MiddleLeft;
            }

            BuildEffectBadges(parent, effectPosition, effectSize, effectStep);
        }

        /// <summary>Timer badges of running effects: the first at <paramref name="effectPosition"/>, more in <paramref name="effectStep"/> direction.</summary>
        void BuildEffectBadges(Transform parent, Vector2 effectPosition, float effectSize, float effectStep)
        {
            for (int i = 0; i < badges.Length; i++)
            {
                Vector2 pos = effectPosition + new Vector2(effectStep * i * (effectSize + 8f), 0f);
                var b = new EffectBadge();
                b.back = MakeImage("Effect " + i, parent, pos, effectSize, ItemIcons.Ring);
                b.rect = b.back.rectTransform;
                b.ring = MakeImage("Timer", b.rect, Vector2.zero, effectSize, ItemIcons.Ring);
                b.ring.type = Image.Type.Filled;
                b.ring.fillMethod = Image.FillMethod.Radial360;
                b.ring.fillOrigin = (int)Image.Origin360.Top;
                b.ring.fillClockwise = true; // the arc that is left shrinks back towards 12 o'clock
                b.icon = MakeImage("Icon", b.rect, Vector2.zero, effectSize * 0.62f, null);
                b.rect.gameObject.SetActive(false);
                badges[i] = b;
            }
        }

        static Image MakeImage(string name, Transform parent, Vector2 position, float size, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = position;
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        Text MakeLabel(string name, Vector2 position, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(480f, 34f);
            rt.anchoredPosition = position;
            var text = go.AddComponent<Text>();
            text.font = GameFont.Default;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        /// <summary>A row of segments above the speed display, with "ENERGY 80 %" on top.</summary>
        void BuildEnergyBar()
        {
            const float width = 440f, height = 22f, gap = 4f, y = 150f;
            energySegments = new Image[segmentCount];
            float w = (width - gap * (segmentCount - 1)) / segmentCount;
            for (int i = 0; i < segmentCount; i++)
            {
                var go = new GameObject("Energy " + i, typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(w, height);
                rt.anchoredPosition = new Vector2(-width * 0.5f + w * 0.5f + i * (w + gap), y);
                var image = go.AddComponent<Image>();
                image.raycastTarget = false;
                image.color = energyEmpty;
                energySegments[i] = image;
            }

            var labelGO = new GameObject("Energy Label", typeof(RectTransform));
            labelGO.transform.SetParent(transform, false);
            var lrt = (RectTransform)labelGO.transform;
            lrt.sizeDelta = new Vector2(width, 30f);
            lrt.anchoredPosition = new Vector2(0f, y + 28f);
            energyLabel = labelGO.AddComponent<Text>();
            energyLabel.font = GameFont.Default;
            energyLabel.fontSize = 20;
            energyLabel.alignment = TextAnchor.MiddleCenter;
            energyLabel.color = new Color(0.75f, 0.8f, 0.95f);
            energyLabel.raycastTarget = false;
            energyLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        static string Format(float seconds)
        {
            if (seconds < 0f) return "--:--.--";
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return $"{m}:{s:00.00}";
        }

        /// <summary>Shows lean (|) and actual steering (#) - useful for fine tuning.</summary>
        static string LeanBar(float lean, float steer)
        {
            const int half = 8;
            var chars = new char[half * 2 + 1];
            for (int i = 0; i < chars.Length; i++) chars[i] = '-';
            chars[half] = '+';
            int li = half + Mathf.RoundToInt(Mathf.Clamp(lean, -1f, 1f) * half);
            int si = half + Mathf.RoundToInt(Mathf.Clamp(steer, -1f, 1f) * half);
            chars[li] = '|';
            chars[si] = '#';
            return "<" + new string(chars) + ">";
        }
    }
}
