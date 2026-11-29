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

        readonly System.Text.StringBuilder sb = new System.Text.StringBuilder(256);

        void Update()
        {
            if (bike == null) return;

            if (speedText != null)
                speedText.text = $"{bike.SpeedKmh:0}<size=28> km/h</size>";

            if (infoText == null) return;
            sb.Clear();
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
