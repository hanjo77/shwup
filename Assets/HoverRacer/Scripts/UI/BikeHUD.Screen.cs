using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Screen layout of the race HUD for desktop and Quest (design: hud.png, 1920 x 1080 units).
    /// Top left lap, top right position, top centre the hexagon slot of the held extra,
    /// bottom left speed and energy, bottom right lap time and best lap.
    /// Desktop: screen overlay. VR: the same panel, fixed to the bike in front of the eyes
    /// (moves with the bike like the cockpit, never with the head - no forced camera motion).
    /// </summary>
    public partial class BikeHUD
    {
        const float RefWidth = 1920f, RefHeight = 1080f;
        const int ValueSize = 72, TopSize = 64;
        static readonly Color Warning = new Color(1f, 0.1f, 0.2f);

        RectTransform screenRoot;
        Text lapText, posText, speedValue, energyValue, lapTimeValue, bestValue, warningText, hintText;
        Image powerIcon;
        Image[] speedBar, energyBar;
        CanvasGroup hintGroup;
        float startTime;

        // Last shown values: texts are only rebuilt when a number changes (no garbage every frame)
        int shownLap = -1, shownLaps = -1, shownPos = -1, shownRacers = -1, shownSpeed = -1, shownRpm = -1;
        int shownEnergyPercent = -1, shownLapMs = int.MinValue, shownBestMs = int.MinValue;

        void BuildScreenLayout()
        {
            var canvas = GetComponent<Canvas>();
            var rt = (RectTransform)transform;
            bool vr = XRSettings.isDeviceActive;

            // The compact cockpit texts of the scene are not part of this layout
            if (speedText != null) speedText.gameObject.SetActive(false);
            if (infoText != null) infoText.gameObject.SetActive(false);

            if (canvas != null)
            {
                if (vr) PlaceVrPanel(canvas, rt);
                else
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 10;
                    var scaler = GetComponent<CanvasScaler>();
                    if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;
                }
            }

            var rootGO = new GameObject("Screen HUD", typeof(RectTransform));
            rootGO.transform.SetParent(transform, false);
            screenRoot = (RectTransform)rootGO.transform;
            screenRoot.anchorMin = Vector2.zero;
            screenRoot.anchorMax = Vector2.one;
            screenRoot.offsetMin = screenRoot.offsetMax = Vector2.zero;

            // One zero-sized anchor per corner: children are placed relative to it, in design pixels
            RectTransform topLeft = Corner("Top Left", new Vector2(0f, 1f));
            RectTransform top = Corner("Top", new Vector2(0.5f, 1f));
            RectTransform topRight = Corner("Top Right", new Vector2(1f, 1f));
            RectTransform bottomLeft = Corner("Bottom Left", new Vector2(0f, 0f));
            RectTransform bottom = Corner("Bottom", new Vector2(0.5f, 0f));
            RectTransform bottomRight = Corner("Bottom Right", new Vector2(1f, 0f));

            lapText = ScreenText("Lap", topLeft, new Vector2(55f, -83f), TopSize, TextAnchor.MiddleLeft);
            posText = ScreenText("Position", topRight, new Vector2(-52f, -83f), TopSize, TextAnchor.MiddleRight);

            // Bars first, so they sit behind icons and values; they start at the icon
            speedBar = BuildBar("Speed Bar", bottomLeft, new Vector2(150f, 187f));
            energyBar = BuildBar("Energy Bar", bottomLeft, new Vector2(150f, 70f));
            MakeImage("Speed Icon", bottomLeft, new Vector2(88f, 187f), 130f, ItemIcons.Speed);
            speedValue = ScreenText("Speed", bottomLeft, new Vector2(175f, 187f), ValueSize, TextAnchor.MiddleLeft);
            powerIcon = MakeImage("Energy Icon", bottomLeft, new Vector2(88f, 72f), 110f, ItemIcons.Power);
            energyValue = ScreenText("Energy", bottomLeft, new Vector2(175f, 68f), ValueSize, TextAnchor.MiddleLeft);

            lapTimeValue = ScreenText("Lap Time", bottomRight, new Vector2(-172f, 187f), ValueSize, TextAnchor.MiddleRight);
            MakeImage("Lap Time Icon", bottomRight, new Vector2(-95f, 187f), 100f, ItemIcons.Clock);
            bestValue = ScreenText("Best Lap", bottomRight, new Vector2(-172f, 68f), ValueSize, TextAnchor.MiddleRight);
            MakeImage("Best Lap Icon", bottomRight, new Vector2(-95f, 65f), 100f, ItemIcons.Clock);
            MakeImage("Best Lap Crown", bottomRight, new Vector2(-95f, 120f), 52f, ItemIcons.Crown);

            warningText = ScreenText("Warning", top, new Vector2(0f, -330f), 56, TextAnchor.MiddleCenter);
            warningText.color = Warning;

            hintText = ScreenText("Control Hints", bottom, new Vector2(0f, 36f), 26, TextAnchor.MiddleCenter);
            hintText.color = new Color(1f, 1f, 1f, 0.75f);
            hintGroup = hintText.gameObject.AddComponent<CanvasGroup>();
            hintText.text = hintSeconds > 0f
                ? Localization.Get(vr ? "hud.hint.vr" : "hud.hint.desktop")
                : "";
            startTime = Time.time;

            if (bike.Items != null)
            {
                // Button hints of the held extra just below the hexagon
                itemText = ScreenText("Extra Hints", top, new Vector2(0f, -262f), 28, TextAnchor.MiddleCenter);
                // The hexagon sprite leaves room for its glow, so it is drawn larger than the outline in the design
                BuildItemSlot(top, new Vector2(0f, -140f), 180f, new Vector2(150f, -140f), 84f, 1f);
            }
        }

        /// <summary>Row of <see cref="segmentCount"/> blocks from <paramref name="start"/> to the right (start = left edge, middle).</summary>
        Image[] BuildBar(string name, Transform parent, Vector2 start)
        {
            int n = segmentCount;
            const float gap = 6f;
            float w = (barLength - gap * (n - 1)) / n;
            var blocks = new Image[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject(name + " " + i, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(w, barHeight);
                rt.anchoredPosition = start + new Vector2(w * 0.5f + i * (w + gap), 0f);
                var image = go.AddComponent<Image>();
                image.raycastTarget = false;
                image.color = energyEmpty;
                blocks[i] = image;
            }
            return blocks;
        }

        /// <summary>Lights the blocks up to <paramref name="fraction"/>; block i keeps its own colour on the red-to-green scale.</summary>
        void FillBar(Image[] blocks, float fraction, bool dark)
        {
            int n = blocks.Length;
            Color.RGBToHSV(barStart, out float h0, out float s0, out float v0);
            Color.RGBToHSV(barEnd, out float h1, out float s1, out float v1);
            for (int i = 0; i < n; i++)
            {
                // Partly filled last block: fainter instead of cut, like the old energy bar
                float fill = Mathf.Clamp01(fraction * n - i);
                if (fill <= 0f || dark)
                {
                    blocks[i].color = energyEmpty;
                    continue;
                }
                float t = n > 1 ? (float)i / (n - 1) : 1f;
                Color c = Color.HSVToRGB(Mathf.Lerp(h0, h1, t), Mathf.Lerp(s0, s1, t), Mathf.Lerp(v0, v1, t));
                c.a = barOpacity * (0.4f + 0.6f * fill);
                blocks[i].color = c;
            }
        }

        /// <summary>World-space panel in front of the seat (camera rig), in the bike's own space.</summary>
        void PlaceVrPanel(Canvas canvas, RectTransform rt)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            rt.sizeDelta = new Vector2(RefWidth, RefHeight);
            rt.localScale = Vector3.one * (vrWidth / RefWidth);
            rt.localRotation = Quaternion.identity;

            Transform parent = rt.parent;
            Camera cam = Camera.main;
            Transform seat = cam != null ? cam.transform.parent : null;
            if (parent == null || seat == null || !seat.IsChildOf(parent.root)) return;
            // Seat = rider's eye point. RiderRig may move the seat to the eyes later and then shifts the HUD by the same amount.
            rt.localPosition = parent.InverseTransformPoint(seat.position) + new Vector3(0f, -vrDrop, vrDistance);
        }

        RectTransform Corner(string name, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(screenRoot, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        /// <summary>Text whose pivot follows the alignment: x is the left edge, right edge or centre, y the middle.</summary>
        static Text ScreenText(string name, Transform parent, Vector2 position, int size, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            float px = alignment == TextAnchor.MiddleLeft ? 0f : alignment == TextAnchor.MiddleRight ? 1f : 0.5f;
            rt.pivot = new Vector2(px, 0.5f);
            rt.sizeDelta = new Vector2(900f, size * 1.4f);
            rt.anchoredPosition = position;
            var text = go.AddComponent<Text>();
            text.font = GameFont.Default;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            // A soft dark edge keeps white text readable over bright neon
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        void UpdateScreenLayout()
        {
            UpdateItem();

            if (race != null)
            {
                int lap = Mathf.Min(race.Lap, race.TotalLaps), laps = race.TotalLaps;
                if (lap != shownLap || laps != shownLaps)
                {
                    shownLap = lap;
                    shownLaps = laps;
                    lapText.text = string.Format(Localization.Get("hud.lap"), lap, laps);
                }
                int pos = race.Position, racers = race.RacerCount;
                if (pos != shownPos || racers != shownRacers)
                {
                    shownPos = pos;
                    shownRacers = racers;
                    posText.text = racers > 1 ? string.Format(Localization.Get("hud.position"), pos, racers) : "";
                }
                SetTime(lapTimeValue, race.CurrentLapTime, ref shownLapMs);
                SetTime(bestValue, race.BestLapTime, ref shownBestMs);
            }

            int speed = Mathf.RoundToInt(bike.SpeedKmh);
            int rpm = CadenceSensor.Enabled && CadenceSensor.Instance.IsDriving ? Mathf.RoundToInt(CadenceSensor.Instance.Rpm) : -1;
            if (speed != shownSpeed || rpm != shownRpm)
            {
                shownSpeed = speed;
                shownRpm = rpm;
                speedValue.text = rpm < 0
                    ? speed + " km/h"
                    : speed + " km/h<size=44>   " + string.Format(Localization.Get("hud.cadence"), rpm) + "</size>";
            }

            float topSpeed = bike.profile != null && bike.profile.maxSpeed > 0f ? bike.profile.maxSpeed : 75f;
            FillBar(speedBar, bike.Speed / topSpeed, false);

            BikeEnergy energy = bike.Energy;
            if (energy != null)
            {
                float fraction = energy.Fraction;
                int percent = Mathf.CeilToInt(fraction * 100f);
                if (percent != shownEnergyPercent)
                {
                    shownEnergyPercent = percent;
                    energyValue.text = percent + "%";
                }
                // White while there is plenty, then the energy colours; low energy blinks
                Color c = fraction > 0.5f ? Color.white : fraction > 0.25f ? energyMid : energyLow;
                if ((fraction <= 0.25f || energy.IsFailed) && !Blink(3f)) c.a = 0.25f;
                energyValue.color = c;
                powerIcon.color = c;
                FillBar(energyBar, fraction, c.a < 1f);
            }
            else if (energyValue.text.Length > 0)
            {
                energyValue.text = "";
                powerIcon.enabled = false;
                foreach (Image block in energyBar) block.enabled = false;
            }

            sb.Clear();
            if (energy != null && energy.IsFailed && Blink(4f)) sb.Append(Localization.Get("hud.failure")).Append('\n');
            if (SeekerMissile.IncomingFor(bike) > 0 && Blink(5f)) sb.Append(Localization.Get("hud.missile.warning"));
            if (sb.Length > 0 || warningText.text.Length > 0) warningText.text = sb.ToString();

            if (hintGroup != null)
            {
                float t = Time.time - startTime;
                hintGroup.alpha = Mathf.Clamp01(hintSeconds - t); // fades out over the last second
                if (t > hintSeconds + 1f) hintText.gameObject.SetActive(false);
            }
        }

        static void SetTime(Text text, float seconds, ref int shownMs)
        {
            int ms = seconds < 0f ? -1 : Mathf.FloorToInt(seconds * 1000f);
            if (ms == shownMs) return;
            shownMs = ms;
            text.text = FormatMs(ms);
        }

        /// <summary>m:ss:fff like in the design, e.g. 1:01:998.</summary>
        static string FormatMs(int ms)
        {
            if (ms < 0) return "-:--:---";
            int m = ms / 60000, s = ms / 1000 % 60, f = ms % 1000;
            return m + ":" + s.ToString("00") + ":" + f.ToString("000");
        }
    }
}
