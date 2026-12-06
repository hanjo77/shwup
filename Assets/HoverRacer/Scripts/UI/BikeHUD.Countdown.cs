using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Start countdown on the race HUD: one big call ("READY!", "SET!", "GO!") in the middle of the screen layout.
    /// In VR it sits on the HUD panel fixed to the bike, so only the text pops - the view never moves.
    /// </summary>
    public partial class BikeHUD
    {
        [Header("Start countdown")]
        [Tooltip("Font size of the countdown call (desktop and VR panel)")]
        [Range(60, 300)] public int countdownSize = 190;
        [Tooltip("Font size of the countdown call on phones")]
        [Range(40, 240)] public int countdownSizePhone = 120;
        [Tooltip("Height of the call above the middle of the HUD (design units)")]
        public float countdownHeight = 80f;
        [Tooltip("Colours of the three calls: almost the BRIGHT red, yellow and green of the ZX Spectrum")]
        public Color countdownReadyColor = new Color(1f, 0.1f, 0.08f);
        public Color countdownSetColor = new Color(1f, 0.95f, 0.08f);
        public Color countdownGoColor = new Color(0.1f, 1f, 0.12f);
        [Tooltip("How much bigger a call starts before it settles (0.5 = 150 %)")]
        [Range(0f, 1.5f)] public float countdownPop = 0.6f;

        Text countdownText;
        CountdownStep shownCountdown;

        void BuildCountdown(bool phone)
        {
            if (race == null) race = FindFirstObjectByType<RaceManager>();
            countdownText = ScreenText("Countdown", screenRoot, phone ? countdownSizePhone : countdownSize, TextAnchor.MiddleCenter);
            Put(countdownText, Centre, new Vector2(0f, phone ? countdownHeight + 150f : countdownHeight));
            var shadow = countdownText.GetComponent<Shadow>();
            if (shadow != null) shadow.effectDistance = new Vector2(6f, -6f);
            countdownText.text = "";
        }

        void UpdateCountdown()
        {
            if (countdownText == null || race == null) return;
            CountdownStep step = race.CountdownShown;
            if (step != shownCountdown)
            {
                shownCountdown = step;
                countdownText.text = step switch
                {
                    CountdownStep.Ready => Localization.Get("countdown.ready"),
                    CountdownStep.Set => Localization.Get("countdown.set"),
                    CountdownStep.Go => Localization.Get("countdown.go"),
                    _ => ""
                };
            }
            if (step == CountdownStep.None) return;

            // Pop in, settle; "Go" fades out at the end of its time
            float age = race.CountdownAge;
            float scale = 1f + countdownPop * Mathf.Exp(-10f * age);
            countdownText.rectTransform.localScale = new Vector3(scale, scale, 1f);
            Color c = step == CountdownStep.Ready ? countdownReadyColor : step == CountdownStep.Set ? countdownSetColor : countdownGoColor;
            if (step == CountdownStep.Go && race.countdownGoShown > 0f)
                c.a = Mathf.Clamp01((race.countdownGoShown - age) / 0.3f);
            countdownText.color = c;
        }
    }
}
