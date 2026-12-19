using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Screen layouts of the race HUD (designs: Hanjo's hud.png and the phone mockups in project files hud/).
    ///
    /// Desktop / Quest (1920 x 1080 units): top left lap, top right position, top centre the hexagon slot of the
    /// held extra, bottom left speed and energy with their block bars, bottom right lap time and best lap.
    /// Desktop: screen overlay. VR: the same panel, fixed to the bike in front of the eyes
    /// (moves with the bike like the cockpit, never with the head - no forced camera motion).
    ///
    /// Phone (<see cref="FlatScreenCanvas"/>, short side 1080 units, follows the orientation):
    /// lap + position top left, times top right (pause is top centre, see <see cref="FlatControls"/>).
    /// Landscape: "27 km/h (speed)(energy) 75%" at the bottom centre, bars running outwards from the icons.
    /// Portrait: "(speed) 27 km/h ... 75% (energy)" above the buttons, icons at the edges, bars running inwards.
    /// The extra is shown on the hexagon button of <see cref="FlatControls"/>; the effect timers sit above its buttons.
    /// </summary>
    public partial class BikeHUD
    {
        const float RefWidth = 1920f, RefHeight = 1080f;
        static readonly Color Warning = new Color(1f, 0.1f, 0.2f);
        static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopCentre = new Vector2(0.5f, 1f), TopRight = new Vector2(1f, 1f);
        static readonly Vector2 BottomLeft = new Vector2(0f, 0f), BottomCentre = new Vector2(0.5f, 0f), BottomRight = new Vector2(1f, 0f);
        static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        RectTransform screenRoot;
        FlatScreenCanvas phoneScreen;
        Text lapText, posText, speedValue, energyValue, lapTimeValue, bestValue, warningText, hintText;
        Image lapIcon, posIcon, speedIcon, powerIcon, lapClock, bestClock, crown;
        Image[] speedBar, energyBar;
        CanvasGroup hintGroup;
        float startTime;

        // Last shown values: texts are only rebuilt when a number changes (no garbage every frame)
        int shownLap = -1, shownLaps = -1, shownPos = -1, shownRacers = -1, shownSpeed = -1, shownRpm = -1;
        int shownEnergyPercent = -1, shownLapMs = int.MinValue, shownBestMs = int.MinValue;

        bool UseScreenLayout => screenLayout && bike != null;

        void BuildScreenLayout()
        {
            bool phone = FlatMode.IsActive;
            bool vr = !phone && XRSettings.isDeviceActive;

            // The compact cockpit texts of the scene are not part of this layout
            if (speedText != null) speedText.gameObject.SetActive(false);
            if (infoText != null) infoText.gameObject.SetActive(false);

            if (phone)
            {
                // Own overlay below the controls (they use sorting order 20), in the race scene so it goes with it
                phoneScreen = FlatScreenCanvas.Create("Race HUD (Screen)", 10);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(phoneScreen.gameObject, gameObject.scene);
                screenRoot = phoneScreen.SafeArea;
            }
            else
            {
                var canvas = GetComponent<Canvas>();
                if (canvas != null)
                {
                    if (vr) PlaceVrPanel(canvas, (RectTransform)transform);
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
            }

            int topSize = phone ? 60 : 64, valueSize = phone ? 60 : 72, timeSize = phone ? 56 : 72;

            // Bars first, so they sit behind icons and values
            speedBar = CreateBar("Speed Bar");
            energyBar = CreateBar("Energy Bar");

            lapIcon = MakeImage("Lap Icon", screenRoot, Vector2.zero, phone ? 66f : 80f, ItemIcons.Lap);
            lapText = ScreenText("Lap", screenRoot, topSize, TextAnchor.MiddleLeft);
            posIcon = MakeImage("Position Icon", screenRoot, Vector2.zero, phone ? 66f : 80f, ItemIcons.Position);
            posText = ScreenText("Position", screenRoot, topSize, phone ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);

            speedIcon = MakeImage("Speed Icon", screenRoot, Vector2.zero, phone ? 105f : 130f, ItemIcons.Speed);
            speedValue = ScreenText("Speed", screenRoot, valueSize, TextAnchor.MiddleLeft);
            powerIcon = MakeImage("Energy Icon", screenRoot, Vector2.zero, phone ? 88f : 110f, ItemIcons.Power);
            energyValue = ScreenText("Energy", screenRoot, valueSize, TextAnchor.MiddleLeft);

            lapTimeValue = ScreenText("Lap Time", screenRoot, timeSize, TextAnchor.MiddleRight);
            lapClock = MakeImage("Lap Time Icon", screenRoot, Vector2.zero, phone ? 78f : 100f, ItemIcons.Clock);
            bestValue = ScreenText("Best Lap", screenRoot, timeSize, TextAnchor.MiddleRight);
            bestClock = MakeImage("Best Lap Icon", screenRoot, Vector2.zero, phone ? 78f : 100f, ItemIcons.Clock);
            crown = MakeImage("Best Lap Crown", screenRoot, Vector2.zero, phone ? 40f : 52f, ItemIcons.Crown);

            warningText = ScreenText("Warning", screenRoot, phone ? 52 : 56, TextAnchor.MiddleCenter);
            warningText.color = Warning;
            BuildCountdown(phone);

            if (!phone)
            {
                hintText = ScreenText("Control Hints", screenRoot, 26, TextAnchor.MiddleCenter);
                hintText.color = new Color(1f, 1f, 1f, 0.75f);
                hintGroup = hintText.gameObject.AddComponent<CanvasGroup>();
                hintText.text = hintSeconds > 0f ? Localization.Get(vr ? "hud.hint.vr" : "hud.hint.desktop") : "";
                startTime = Time.time;
            }

            if (phone)
            {
                // The hexagon button of the controls shows the extra; only the effect timers are ours
                if (bike.Items != null && FlatControls.Active != null && FlatControls.Active.EffectAnchor != null)
                    BuildEffectBadges(FlatControls.Active.EffectAnchor, new Vector2(92f, 0f), 84f, -1f);
                phoneScreen.Subscribe(LayoutPhone);
            }
            else
            {
                LayoutDesktop();
                if (bike.Items != null)
                {
                    var top = new GameObject("Top", typeof(RectTransform)).GetComponent<RectTransform>();
                    top.SetParent(screenRoot, false);
                    Put(top, TopCentre, Vector2.zero);
                    top.sizeDelta = Vector2.zero;
                    // Button hints of the held extra just below the hexagon
                    itemText = ScreenText("Extra Hints", top, 28, TextAnchor.MiddleCenter);
                    Put(itemText.rectTransform, Centre, new Vector2(0f, -262f));
                    // The hexagon sprite leaves room for its glow, so it is drawn larger than the outline in the design
                    BuildItemSlot(top, new Vector2(0f, -140f), 180f, new Vector2(150f, -140f), 84f, 1f);
                }
            }
        }

        /// <summary>Places everything after the design hud.png (1920 x 1080).</summary>
        void LayoutDesktop()
        {
            Put(lapIcon, TopLeft, new Vector2(85f, -83f));
            Put(lapText, TopLeft, new Vector2(140f, -83f));
            Put(posText, TopRight, new Vector2(-137f, -83f));
            Put(posIcon, TopRight, new Vector2(-87f, -80f));

            // Bars start a little after the icon and run to the right, behind the value
            float barX = 88f + 65f + barGap;
            PlaceBar(speedBar, BottomLeft, barX, 187f, 1f, barLength, barHeight);
            PlaceBar(energyBar, BottomLeft, barX, 70f, 1f, barLength, barHeight);
            Put(speedIcon, BottomLeft, new Vector2(88f, 187f));
            Put(speedValue, BottomLeft, new Vector2(barX + 20f, 187f));
            Put(powerIcon, BottomLeft, new Vector2(88f, 72f));
            Put(energyValue, BottomLeft, new Vector2(barX + 20f, 68f));

            Put(lapTimeValue, BottomRight, new Vector2(-172f, 187f));
            Put(lapClock, BottomRight, new Vector2(-95f, 187f));
            Put(bestValue, BottomRight, new Vector2(-172f, 68f));
            Put(bestClock, BottomRight, new Vector2(-95f, 65f));
            Put(crown, BottomRight, new Vector2(-95f, 120f));

            Put(warningText, TopCentre, new Vector2(0f, -330f));
            Put(hintText, BottomCentre, new Vector2(0f, 36f));
        }

        /// <summary>Phone layout, called again whenever the phone turns.</summary>
        void LayoutPhone(bool portrait)
        {
            if (screenRoot == null) return;
            const float m = 40f; // margin inside the safe area
            Put(lapIcon, TopLeft, new Vector2(m + 40f, -70f));
            Put(lapText, TopLeft, new Vector2(m + 85f, -70f));
            Put(posIcon, TopLeft, new Vector2(m + 40f, -145f));
            Put(posText, TopLeft, new Vector2(m + 85f, -145f));

            Put(lapTimeValue, TopRight, new Vector2(-m - 110f, -70f));
            Put(lapClock, TopRight, new Vector2(-m - 40f, -70f));
            Put(bestValue, TopRight, new Vector2(-m - 110f, -170f));
            Put(bestClock, TopRight, new Vector2(-m - 40f, -172f));
            Put(crown, TopRight, new Vector2(-m - 40f, -112f));

            Put(warningText, Centre, new Vector2(0f, 150f));

            float height = barHeight * 0.9f;
            if (portrait)
            {
                // "(speed) 27 km/h ......  75% (energy)": icons at the edges, bars from the icons towards the middle
                float y = phoneValueRowPortrait;
                float barStart = m + 50f + 52f + barGap;
                float length = Mathf.Max(100f, FlatScreenCanvas.ShortSide * 0.5f - barStart - 15f); // portrait: 1080 units wide
                speedValue.alignment = TextAnchor.MiddleLeft;
                energyValue.alignment = TextAnchor.MiddleRight;
                PlaceBar(speedBar, BottomLeft, barStart, y, 1f, length, height);
                PlaceBar(energyBar, BottomRight, -barStart, y, -1f, length, height);
                Put(speedIcon, BottomLeft, new Vector2(m + 50f, y));
                Put(speedValue, BottomLeft, new Vector2(barStart + 15f, y));
                Put(powerIcon, BottomRight, new Vector2(-m - 50f, y));
                Put(energyValue, BottomRight, new Vector2(-barStart - 15f, y));
            }
            else
            {
                // "27 km/h (speed)(energy) 75%" at the bottom centre, bars from the icons outwards
                float y = phoneValueRowLandscape;
                float length = phoneBarLengthLandscape;
                speedValue.alignment = TextAnchor.MiddleRight;
                energyValue.alignment = TextAnchor.MiddleLeft;
                PlaceBar(speedBar, BottomCentre, -65f - 52f - barGap, y, -1f, length, height);
                PlaceBar(energyBar, BottomCentre, 60f + 44f + barGap, y, 1f, length, height);
                Put(speedIcon, BottomCentre, new Vector2(-65f, y));
                Put(powerIcon, BottomCentre, new Vector2(60f, y));
                Put(speedValue, BottomCentre, new Vector2(-65f - 52f - barGap - 20f, y));
                Put(energyValue, BottomCentre, new Vector2(60f + 44f + barGap + 20f, y));
            }
            // The text pivot follows its alignment (x = left edge, right edge or centre)
            SetPivot(speedValue);
            SetPivot(energyValue);
        }

        static void SetPivot(Text text)
        {
            float px = text.alignment == TextAnchor.MiddleLeft ? 0f : text.alignment == TextAnchor.MiddleRight ? 1f : 0.5f;
            text.rectTransform.pivot = new Vector2(px, 0.5f);
        }

        static void Put(Graphic g, Vector2 anchor, Vector2 position)
        {
            if (g != null) Put(g.rectTransform, anchor, position);
        }

        static void Put(RectTransform rt, Vector2 anchor, Vector2 position)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = position;
        }

        Image[] CreateBar(string name)
        {
            var blocks = new Image[segmentCount];
            for (int i = 0; i < blocks.Length; i++)
            {
                var go = new GameObject(name + " " + i, typeof(RectTransform));
                go.transform.SetParent(screenRoot, false);
                var image = go.AddComponent<Image>();
                image.raycastTarget = false;
                image.color = energyEmpty;
                blocks[i] = image;
            }
            return blocks;
        }

        /// <summary>
        /// Lines the blocks up from <paramref name="startX"/> (the end next to the icon) in <paramref name="direction"/>
        /// (+1 right, -1 left). Block 0 sits next to the icon.
        /// </summary>
        static void PlaceBar(Image[] blocks, Vector2 anchor, float startX, float y, float direction, float length, float height)
        {
            int n = blocks.Length;
            const float gap = 6f;
            float w = (length - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                RectTransform rt = blocks[i].rectTransform;
                rt.anchorMin = rt.anchorMax = anchor;
                rt.sizeDelta = new Vector2(w, height);
                rt.anchoredPosition = new Vector2(startX + direction * (w * 0.5f + i * (w + gap)), y);
            }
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

        /// <summary>"3/4" with a big current number and a normal "/4" - the icon next to it says whether it is the lap or the place.</summary>
        string BigCount(Text text, int current, int total, Color? color = null)
        {
            string number = $"<size={Mathf.RoundToInt(text.fontSize * currentNumberScale)}>{current}</size>";
            if (color.HasValue) number = $"<color=#{ColorUtility.ToHtmlStringRGB(color.Value)}>{number}</color>";
            return number + "/" + total;
        }

        /// <summary>Gold, silver or bronze for places 1 to 3, none (white) after that.</summary>
        Color? PodiumColor(int place) =>
            podiumColors != null && place >= 1 && place <= podiumColors.Length ? podiumColors[place - 1] : (Color?)null;

        /// <summary>Text whose pivot follows the alignment: x is the left edge, right edge or centre, y the middle.</summary>
        static Text ScreenText(string name, Transform parent, int size, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(900f, size * 1.4f);
            var text = go.AddComponent<Text>();
            text.font = GameFont.Default;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            SetPivot(text);
            // A soft dark edge keeps white text readable over bright neon
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        void UpdateScreenLayout()
        {
            UpdateItem();
            UpdateCountdown();

            if (race != null)
            {
                int lap = Mathf.Min(race.Lap, race.TotalLaps), laps = race.TotalLaps;
                if (lap != shownLap || laps != shownLaps)
                {
                    shownLap = lap;
                    shownLaps = laps;
                    lapText.text = BigCount(lapText, lap, laps);
                }
                int pos = race.Position, racers = race.RacerCount;
                if (pos != shownPos || racers != shownRacers)
                {
                    shownPos = pos;
                    shownRacers = racers;
                    bool show = racers > 1;
                    posText.text = show ? BigCount(posText, pos, racers, PodiumColor(pos)) : "";
                    posIcon.enabled = show;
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
                    : speed + " km/h<size=" + (speedValue.fontSize * 6 / 10) + ">   " + string.Format(Localization.Get("hud.cadence"), rpm) + "</size>";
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
            if (race != null && race.WrongWay && Blink(3f))
            {
                if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.Append('\n');
                sb.Append(Localization.Get("hud.wrongway"));
            }
            if (sb.Length > 0 || warningText.text.Length > 0) warningText.text = sb.ToString();

            if (hintGroup != null)
            {
                float t = Time.time - startTime;
                hintGroup.alpha = Mathf.Clamp01(hintSeconds - t); // fades out over the last second
                if (t > hintSeconds + 1f) hintText.gameObject.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (phoneScreen != null) Destroy(phoneScreen.gameObject);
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
