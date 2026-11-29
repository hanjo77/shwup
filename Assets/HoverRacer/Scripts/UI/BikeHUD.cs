using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Cockpit-Anzeige auf einem World-Space-Canvas am Lenker.
    /// In VR gehören Anzeigen IN die Welt (Cockpit), nicht an den Bildschirmrand.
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
                sb.Append("Runde ").Append(race.Lap).Append("   ").Append(Format(race.CurrentLapTime)).Append('\n');
                sb.Append("Letzte ").Append(Format(race.LastLapTime))
                  .Append("   Beste ").Append(Format(race.BestLapTime)).Append('\n');
            }
            if (input != null) sb.Append(LeanBar(input.LeanRaw, input.Steer)).Append('\n');
            sb.Append(XRSettings.isDeviceActive
                ? "<size=20>A: zentrieren   X: zurücksetzen</size>"
                : "<size=20>WASD/Pfeile   Leertaste: ducken   R: zurück</size>");
            infoText.text = sb.ToString();
        }

        static string Format(float seconds)
        {
            if (seconds < 0f) return "--:--.--";
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return $"{m}:{s:00.00}";
        }

        /// <summary>Zeigt Neigung (|) und tatsächliche Lenkung (#) - hilfreich beim Feintuning.</summary>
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
