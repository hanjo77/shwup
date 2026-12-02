using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Cockpit display on a world-space canvas at the handlebar.
    /// In VR, displays belong IN the world (cockpit), not at the screen edge.
    /// </summary>
    public class BikeHUD : MonoBehaviour
    {
        public HoverbikeController bike;
        public RaceManager race;
        public BikeInput input;
        public Text speedText;
        public Text infoText;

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

        readonly System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
        int shownEnergy = -1;

        void Start()
        {
            if (bike != null && bike.Energy != null && (energySegments == null || energySegments.Length == 0))
                BuildEnergyBar();
        }

        void Update()
        {
            if (bike == null) return;
            UpdateEnergyBar();

            if (speedText != null)
                speedText.text = $"{bike.SpeedKmh:0}<size=28> km/h</size>";

            if (infoText == null) return;
            sb.Clear();
            if (bike.Energy != null && bike.Energy.IsFailed && Blink(4f))
                sb.Append("<color=#FF1A33><b>").Append(Localization.Get("hud.failure")).Append("</b></color>\n");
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
            energyLabel.font = speedText != null ? speedText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
