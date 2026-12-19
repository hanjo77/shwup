using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoverRacer
{
    /// <summary>
    /// "BRAVO!" or "PFUI!" panel shown after the finish, depending on the final position.
    /// It hangs in front of the rider as part of the bike (world-space canvas, child of the bike),
    /// so it stays calm in view while the bike rolls out - nothing moves the camera.
    /// Built in code by <see cref="Create"/>, so existing race scenes get it without a rebuild.
    /// </summary>
    public class RaceResultScreen : MonoBehaviour
    {
        public GameObject panel;
        public Text title;
        public Text comment;
        public Text place;
        public Text times;
        public Text hint;
        [Tooltip("'New track unlocked: ...' line (created at runtime when empty)")]
        public Text unlock;
        [Tooltip("'Race again' / 'Track selection' buttons (clickable with the mouse; VR and gamepad use A / B, phones their own buttons)")]
        public MenuButton againButton, tracksButton;
        [Tooltip("'Next track' button, only shown when the next race is open (created at runtime when empty)")]
        public MenuButton nextButton;

        /// <summary>Called by the buttons; set by the <see cref="RaceManager"/>.</summary>
        public System.Action onAgain, onTrackSelect, onNext;

        /// <summary>Show the 'Next track' button (set by the <see cref="RaceManager"/> before <see cref="Show(int,int,float,float,UnlockResult)"/>).</summary>
        [HideInInspector] public bool showNext;

        [Tooltip("Worst position that still gets a 'Bravo'. 0 = better half of the field")]
        [Min(0)] public int bravoMaxPosition = 0;
        public Color bravoColor = new Color(0.1f, 0.9f, 1f);
        public Color pfuiColor = new Color(1f, 0.15f, 0.75f);

        [Header("VR placement (fixed to the bike in front of the seat, never to the head)")]
        [Tooltip("VR only: distance of the panel from the rider's eyes (m)")]
        [Min(0.5f)] public float vrDistance = 1.9f;
        [Tooltip("VR only: how far above eye height the panel centre sits (degrees, negative = lower)")]
        [Range(-30f, 30f)] public float vrRaise = 0f;

        [Header("Desktop placement")]
        [Tooltip("Desktop only: distance of the panel from the camera (m). It is put where the desktop camera looks when it appears, " +
                 "so it stays centred whatever camera position and view pitch the scene uses")]
        [Min(0.3f)] public float desktopDistance = 1.9f;
        [Tooltip("Desktop only: how far above the centre of the view the panel sits (degrees)")]
        [Range(-30f, 30f)] public float desktopRaise = 4f;

        bool bravo;
        float shownAt = -1f;
        ResultTrophy trophy;

        static readonly Color Soft = new Color(0.75f, 0.8f, 0.95f);

        void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        void Start()
        {
            // In Start, not Awake: Create() fills in the buttons only after AddComponent has run Awake
            if (againButton != null) againButton.onClick.AddListener(() => onAgain?.Invoke());
            if (tracksButton != null) tracksButton.onClick.AddListener(() => onTrackSelect?.Invoke());
            if (nextButton != null) nextButton.onClick.AddListener(() => onNext?.Invoke());
        }

        void OnDestroy()
        {
            if (trophy != null) Destroy(trophy.gameObject);
        }

        public void Show(int position, int racers, float raceTime, float bestLap) =>
            Show(position, racers, raceTime, bestLap, default);

        /// <summary>Shows the result plus what it unlocked (new track / new league) or which place would have.</summary>
        public void Show(int position, int racers, float raceTime, float bestLap, UnlockResult unlocked)
        {
            if (unlock != null) ShowUnlock(unlocked);
            // Celebrate every place that counts for the league (default: top 3), else the better half of the field
            int bravoLimit = bravoMaxPosition > 0 ? bravoMaxPosition : unlocked.neededPlace;
            bravo = RaceResult.IsBravo(position, racers, bravoLimit);
            Color main = bravo ? bravoColor : pfuiColor;
            Color accent = bravo ? pfuiColor : bravoColor;

            title.text = Localization.Get(bravo ? "result.bravo" : "result.pfui");
            if (SoundProfile.Active.effects.announceResult) AnnouncerVoice.Say(bravo ? AnnouncerVoice.Bravo : AnnouncerVoice.Pfui);
            title.color = main;
            var shadow = title.GetComponent<Shadow>();
            if (shadow != null) shadow.effectColor = accent;
            comment.text = Localization.Get(RaceResult.CommentKey(position, racers, bravo, OnlineRace.Active));
            place.text = Localization.Format("result.place", position, racers);
            times.text = Localization.Format("result.times", FormatTime(raceTime), FormatTime(bestLap));
            // Phones show "race again" / "main menu" buttons instead (FlatControls)
            hint.text = FlatMode.IsActive ? "" : Localization.Get(XRSettings.isDeviceActive ? "result.hint.vr" : "result.hint.desktop");
            if (againButton != null)
            {
                againButton.gameObject.SetActive(!FlatMode.IsActive);
                // Online: "LOBBY" (back to the same players) instead of "Race again"
                againButton.label.text = Localization.Get(OnlineRace.Active ? "online.lobby" : "flat.again");
            }
            if (tracksButton != null)
            {
                tracksButton.gameObject.SetActive(!FlatMode.IsActive);
                // Online: "LEAVE" (out of the session) instead of "Track selection"
                tracksButton.label.text = Localization.Get(OnlineRace.Active ? "online.leave" : "result.tracks");
            }
            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(!FlatMode.IsActive && showNext);
                nextButton.label.text = Localization.Get("result.next");
            }
            LayoutButtons(showNext && nextButton != null);

            var frame = panel.GetComponent<Outline>();
            if (frame != null) frame.effectColor = main;

            if (!FlatMode.IsActive)
            {
                if (XRSettings.isDeviceActive) PlaceInVrView();
                else
                {
                    PlaceInDesktopView();
                    // Desktop: drawn over the world, so track walls and the bike nose never cut through it
                    DrawOnTop.Apply(gameObject);
                }
            }
            panel.SetActive(true);
            shownAt = Time.time;

            // The spinning 3D trophy (places 1-3 by default, see TrophyProfile). Phones: in front of the camera
            if (trophy != null) Destroy(trophy.gameObject);
            trophy = ResultTrophy.Show(FlatMode.IsActive ? null : transform, position);
            if (trophy != null && FlatMode.IsActive) trophy.screenPanel = (RectTransform)transform;
        }

        void ShowUnlock(UnlockResult u)
        {
            string text = "";
            Color color = Soft;
            if (u.newLeague != null)
            {
                text = Localization.Format("result.unlock.league", u.newLeague.DisplayName.ToUpperInvariant());
                color = u.newLeague.color;
            }
            else if (u.newTrack != null)
            {
                text = Localization.Format("result.unlock.track", u.newTrack.DisplayName.ToUpperInvariant());
                color = bravoColor;
            }
            else if (u.leagueCleared) text = Localization.Get("result.unlock.cleared");
            else if (!u.qualified && !u.alreadyQualified && u.neededPlace > 0)
                text = u.neededPlace == 1 ? Localization.Get("result.unlock.need.win")
                                          : Localization.Format("result.unlock.need", u.neededPlace);
            unlock.text = text;
            unlock.color = color;
        }

        /// <summary>
        /// VR: puts the panel straight ahead of the seat (the rider's eye point), <see cref="vrRaise"/> degrees up.
        /// Only bike-local maths: the panel rides with the bike and does not follow the head (VR comfort).
        /// </summary>
        void PlaceInVrView()
        {
            Transform parent = transform.parent;
            Camera cam = Camera.main;
            Transform seat = cam != null ? cam.transform.parent : null;
            if (parent == null || seat == null || !seat.IsChildOf(parent.root)) return;
            Vector3 eyes = parent.InverseTransformPoint(seat.position);
            Vector3 dir = Quaternion.AngleAxis(-vrRaise, Vector3.right) * Vector3.forward;
            transform.localPosition = eyes + dir * vrDistance;
            transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        /// <summary>
        /// Desktop: moves the panel into the middle of the camera's view (it stays a child of the bike, so it rides along).
        /// In VR the head moves freely, so there the panel keeps its fixed place above the cockpit.
        /// </summary>
        void PlaceInDesktopView()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Transform c = cam.transform;
            Vector3 dir = Quaternion.AngleAxis(-desktopRaise, c.right) * c.forward;
            transform.SetPositionAndRotation(c.position + dir * desktopDistance, Quaternion.LookRotation(dir, c.up));
        }

        /// <summary>
        /// Desktop: the panel rides with <paramref name="cam"/> instead of the bike (the honour lap camera circles the bike,
        /// the panel must stay in the middle of the view). Phones show the panel on the screen anyway; VR never gets here.
        /// </summary>
        public void RideWith(Camera cam, RaceProfile layout)
        {
            if (cam == null || layout == null || XRSettings.isDeviceActive && !FlatMode.IsActive) return;
            float scale = Mathf.Clamp(layout.orbitPanelScale, 0.1f, 1f);
            if (FlatMode.IsActive)
            {
                // Smaller and higher on the screen, the bike shows below it; FlatControls moves its buttons along
                OrbitView = true;
                orbitFlatScale = scale;
                orbitFlatY = new Vector2(layout.orbitFlatPanelY, layout.orbitFlatPanelYPortrait);
                var rt = (RectTransform)transform;
                FlatScreenCanvas screen = rt.GetComponentInParent<FlatScreenCanvas>();
                if (screen != null) screen.Subscribe(portrait => ApplyFlatLayout(rt, portrait)); // after the normal layout, so it wins
                return;
            }
            // Desktop: further away = smaller, raised above the middle; the trophy keeps standing on top of it
            OrbitView = true;
            transform.SetParent(cam.transform, false);
            Vector3 dir = Quaternion.Euler(-layout.orbitDesktopPanelRaise, 0f, 0f) * Vector3.forward;
            transform.localPosition = dir * (desktopDistance / scale);
            transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        /// <summary>True while the honour lap camera circles the bike (smaller, higher result panel; see <see cref="RideWith"/>).</summary>
        public static bool OrbitView { get; private set; }
        static float orbitFlatScale = 1f;
        static Vector2 orbitFlatY; // x = landscape, y = portrait

        /// <summary>
        /// Two buttons (race again | track selection), or three with 'Next track' on the right; the suggested
        /// next step gets the magenta frame (next track when there is one, else the track selection).
        /// </summary>
        void LayoutButtons(bool three)
        {
            if (FlatMode.IsActive) return;
            float width = three ? 300f : 360f;
            int fontSize = three ? 34 : 40;
            MenuButton[] row = three ? new[] { againButton, tracksButton, nextButton } : new[] { againButton, tracksButton };
            float step = three ? 320f : 400f;
            for (int i = 0; i < row.Length; i++)
            {
                MenuButton b = row[i];
                if (b == null) continue;
                var rt = (RectTransform)b.transform;
                rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
                rt.anchoredPosition = new Vector2((i - (row.Length - 1) * 0.5f) * step, ButtonRowY);
                if (b.label != null)
                {
                    b.label.fontSize = fontSize;
                    b.label.rectTransform.sizeDelta = rt.sizeDelta;
                }
                b.Selected = i == row.Length - 1;
                b.FitColliderToRect();
            }
        }

        bool hoverAgain, hoverTracks, hoverNext;

        /// <summary>
        /// Mouse on the result buttons. Done with screen rectangles, not with physics rays: the panel is a child
        /// of the bike's Rigidbody, so its button colliders are part of the bike and a ray is not reliable there.
        /// Works whenever a mouse is there (also with a headset connected while you look at the Game view).
        /// </summary>
        void UpdateMouse()
        {
            if (FlatMode.IsActive || panel == null || !panel.activeInHierarchy) return;
            Camera cam = Camera.main;
            if (cam == null) return;
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            bool click = mouse.leftButton.wasPressedThisFrame;
#else
            Vector2 position = Input.mousePosition;
            bool click = Input.GetMouseButtonDown(0);
#endif
            MouseOn(againButton, ref hoverAgain, position, click, cam);
            MouseOn(tracksButton, ref hoverTracks, position, click, cam);
            MouseOn(nextButton, ref hoverNext, position, click, cam);
        }

        static void MouseOn(MenuButton button, ref bool hovered, Vector2 position, bool click, Camera cam)
        {
            if (button == null) return;
            bool over = button.isActiveAndEnabled &&
                        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform, position, cam);
            if (over != hovered)
            {
                hovered = over;
                button.SetHover(over);
            }
            if (over && click) button.Click();
        }

        void Update()
        {
            UpdateMouse();
            if (shownAt < 0f || title == null) return;
            float t = Time.time - shownAt;
            // Only the title text moves (pop-in, then a pulse or a mocking wobble); the view stays still
            float pop = 1f + 0.6f * Mathf.Exp(-8f * t) * Mathf.Cos(18f * t);
            if (bravo)
            {
                title.transform.localScale = Vector3.one * (pop + 0.04f * Mathf.Sin(t * 4f));
                title.transform.localRotation = Quaternion.identity;
            }
            else
            {
                title.transform.localScale = Vector3.one * pop;
                title.transform.localRotation = Quaternion.Euler(0f, 0f, 5f * Mathf.Sin(t * 7f));
            }
        }

        /// <summary>"m:ss.cc", or "--:--.--" for a negative time (also used by the track card).</summary>
        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--.--";
            int m = (int)(seconds / 60f);
            float s = seconds - m * 60f;
            return $"{m}:{s:00.00}";
        }

        // ======================================================================== Building

        /// <summary>Creates the hidden result panel in front of the rider seat of <paramref name="bike"/>.</summary>
        public static RaceResultScreen Create(Transform bike)
        {
            OrbitView = false; // static: a new race starts with the normal layout
            var canvasGO = new GameObject("Result Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGO.transform.SetParent(bike, false);
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            canvasGO.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f; // sharper text in world space
            var rt = (RectTransform)canvasGO.transform;
            rt.sizeDelta = PanelSize;
            rt.localPosition = new Vector3(0f, 1.1f, 1.9f); // start value; Show() moves it in front of the eyes (VR) or the camera (desktop)
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * 0.0013f;     // 1000 units = 1.3 m

            Font font = GameFont.Default;
            var screen = canvasGO.AddComponent<RaceResultScreen>();

            var panelGO = new GameObject("Panel", typeof(RectTransform));
            panelGO.transform.SetParent(rt, false);
            var prt = (RectTransform)panelGO.transform;
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            var plate = panelGO.AddComponent<Image>();
            plate.color = new Color(0.02f, 0.02f, 0.06f, 0.92f);
            plate.raycastTarget = false;
            var frame = panelGO.AddComponent<Outline>();
            frame.effectDistance = new Vector2(6f, -6f);

            screen.panel = panelGO;
            screen.title = MakeText(prt, "Title", font, 150, FontStyle.Bold, new Vector2(0f, 210f), new Vector2(1000f, 190f), Color.white);
            var chroma = screen.title.gameObject.AddComponent<Shadow>();
            chroma.effectDistance = new Vector2(6f, -6f);
            screen.comment = MakeText(prt, "Comment", font, 40, FontStyle.Normal, new Vector2(0f, 100f), new Vector2(980f, 60f), Color.white);
            screen.place = MakeText(prt, "Place", font, 60, FontStyle.Bold, new Vector2(0f, 20f), new Vector2(980f, 80f), Color.white);
            screen.times = MakeText(prt, "Times", font, 32, FontStyle.Normal, new Vector2(0f, -55f), new Vector2(980f, 50f), Soft);
            screen.unlock = MakeText(prt, "Unlock", font, 30, FontStyle.Bold, new Vector2(0f, -108f), new Vector2(980f, 44f), Soft);
            screen.hint = MakeText(prt, "Hint", font, 26, FontStyle.Normal, new Vector2(0f, -285f), new Vector2(980f, 40f), new Color(0.5f, 0.55f, 0.7f));
            screen.againButton = MakeButton(prt, "Again Button", font, new Vector2(-200f, ButtonRowY), false);
            screen.tracksButton = MakeButton(prt, "Track Select Button", font, new Vector2(200f, ButtonRowY), true);
            screen.nextButton = MakeButton(prt, "Next Track Button", font, new Vector2(320f, ButtonRowY), false);
            screen.nextButton.gameObject.SetActive(false);

            panelGO.SetActive(false);

            // Phone build: on the screen instead of in front of the seat (the chase camera is behind the bike)
            if (FlatMode.IsActive)
            {
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = rt.sizeDelta;
                FlatControls.MoveCanvasToScreen(canvasGO.GetComponent<Canvas>(), new Vector2(0.5f, 0.5f), FlatPosition(false), FlatScale(false), 15,
                                                FlatPosition(true), FlatScale(true));
                FlatScreenCanvas flatScreen = rt.GetComponentInParent<FlatScreenCanvas>();
                if (flatScreen != null) flatScreen.Subscribe(portrait => ApplyFlatLayout(rt, portrait));
            }
            return screen;
        }

        // Phone/flat placement on the screen canvas. Low enough that the 3D trophy (TrophyProfile.flatOffsetFromCamera)
        // shows above the panel; the FlatControls buttons fill the panel's bottom row, where the VR/desktop buttons are.
        public static Vector2 FlatPosition(bool portrait) =>
            OrbitView ? new Vector2(0f, portrait ? orbitFlatY.y : orbitFlatY.x)
                      : portrait ? new Vector2(0f, -150f) : new Vector2(0f, -110f);
        public static float FlatScale(bool portrait) => (portrait ? 0.95f : 0.85f) * (OrbitView ? orbitFlatScale : 1f);
        /// <summary>
        /// Width (screen canvas units) of the phone's result button row (FlatControls: 2 x 380 or 3 x 255 with gaps),
        /// plus a margin on each side. The panel is never narrower than this on the screen, also when it is scaled down.
        /// </summary>
        const float FlatButtonRowWidth = 800f + 2f * 30f;

        /// <summary>Phones: position, scale and width of the panel on the screen canvas (called again when the phone turns).</summary>
        static void ApplyFlatLayout(RectTransform rt, bool portrait)
        {
            if (rt == null) return;
            float scale = FlatScale(portrait);
            rt.anchoredPosition = FlatPosition(portrait);
            rt.localScale = Vector3.one * scale;
            // Wider, not taller: the text stays as it is and the button row fits inside the frame
            rt.sizeDelta = new Vector2(Mathf.Max(PanelSize.x, FlatButtonRowWidth / Mathf.Max(0.1f, scale)), PanelSize.y);
            if (rt.Find("Panel") is RectTransform plate) plate.sizeDelta = rt.sizeDelta; // centred on phones, not stretched
        }

        static readonly Vector2 PanelSize = new Vector2(1000f, 660f);

        public static float FlatButtonY(bool portrait) => FlatPosition(portrait).y + ButtonRowY * FlatScale(portrait);
        const float ButtonRowY = -195f;

        /// <summary>A <see cref="MenuButton"/> like in the main menu (the mouse pointer clicks it on desktop).</summary>
        static MenuButton MakeButton(RectTransform parent, string name, Font font, Vector2 position, bool highlighted)
        {
            var size = new Vector2(360f, 84f);
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);
            Text label = MakeText(rt, "Label", font, 40, FontStyle.Bold, Vector2.zero, size, Color.white);
            var button = go.AddComponent<MenuButton>(); // also adds the BoxCollider
            button.background = bg;
            button.label = label;
            button.frame = outline;
            button.Selected = highlighted; // magenta frame: the suggested next step
            button.FitColliderToRect();
            return button;
        }

        static Text MakeText(RectTransform parent, string name, Font font, int size, FontStyle style, Vector2 position, Vector2 rectSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = rectSize;
            rt.anchoredPosition = position;
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
