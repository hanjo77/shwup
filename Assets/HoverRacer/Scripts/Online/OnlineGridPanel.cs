using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Message plate of an online race on the grid, built at runtime: "Waiting for all racers" with one line per racer
    /// (loading / on the grid), or a single message ("Race cancelled", "Connection lost").
    /// VR and desktop: a plate in front of the bike like the result screen; phones: on the screen.
    /// Nothing to click: the lobby in the main menu has all the choices.
    /// </summary>
    public class OnlineGridPanel : MonoBehaviour
    {
        GameObject plate;
        Text title, list;

        const int MaxListLines = 8;

        /// <summary>Only a title line. Null or empty hides the panel.</summary>
        public void ShowMessage(string message)
        {
            if (plate == null) return;
            bool visible = !string.IsNullOrEmpty(message);
            if (visible) PlaceOnce();
            SetActive(plate, visible);
            if (!visible) return;
            Layout(false);
            SetText(title, message);
            SetText(list, "");
        }

        /// <summary>Title plus one line per racer.</summary>
        public void ShowWaiting(string heading, IReadOnlyList<string> lines)
        {
            if (plate == null) return;
            PlaceOnce();
            SetActive(plate, true);
            Layout(true);
            SetText(title, heading);
            sb.Clear();
            for (int i = 0; i < lines.Count && i < MaxListLines; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(lines[i]);
            }
            SetText(list, sb.ToString());
        }

        public void Hide()
        {
            if (plate != null) SetActive(plate, false);
        }

        bool placed;

        /// <summary>Title with the list, or a slim plate with just the title line.</summary>
        void Layout(bool withList)
        {
            ((RectTransform)plate.transform).sizeDelta = withList ? PanelSize : new Vector2(PanelSize.x, 150f);
            title.rectTransform.anchoredPosition = new Vector2(0f, withList ? 170f : 0f);
        }

        /// <summary>Same distance and size as the result screen.</summary>
        const float ViewDistance = 1.9f;

        /// <summary>
        /// Puts the panel into the middle of the view, the first time it is shown (the camera exists by then), like the result
        /// screen: VR straight ahead of the seat (bike-local, it does not follow the head), desktop in front of the camera and
        /// drawn over the world (track walls and the bike nose never cut through it). Phones have it on the screen anyway.
        /// </summary>
        void PlaceOnce()
        {
            if (placed || FlatMode.IsActive) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            placed = true;
            if (UnityEngine.XR.XRSettings.isDeviceActive)
            {
                Transform parent = transform.parent;
                Transform seat = cam.transform.parent;
                if (parent == null || seat == null || !seat.IsChildOf(parent.root)) return;
                Vector3 eyes = parent.InverseTransformPoint(seat.position);
                transform.localPosition = eyes + Vector3.forward * ViewDistance;
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                Transform c = cam.transform;
                transform.SetPositionAndRotation(c.position + c.forward * ViewDistance, Quaternion.LookRotation(c.forward, c.up));
                DrawOnTop.Apply(gameObject);
            }
        }

        readonly System.Text.StringBuilder sb = new System.Text.StringBuilder();

        static void SetText(Text t, string value)
        {
            if (t != null && t.text != value) t.text = value;
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        // ======================================================================== Building

        static readonly Vector2 PanelSize = new Vector2(1000f, 480f);

        public static OnlineGridPanel Create(Transform bike)
        {
            var canvasGO = new GameObject("Online Grid Panel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGO.transform.SetParent(bike, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGO.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rt = (RectTransform)canvasGO.transform;
            rt.sizeDelta = PanelSize;
            rt.localPosition = new Vector3(0f, 1.45f, 2.6f); // in front of the rider's eyes, like the result screen
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * 0.0013f;          // 1000 units = 1.3 m

            var plateGO = new GameObject("Plate", typeof(RectTransform));
            plateGO.transform.SetParent(rt, false);
            var prt = (RectTransform)plateGO.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = PanelSize;
            var image = plateGO.AddComponent<Image>();
            image.color = new Color(0.02f, 0.02f, 0.06f, 0.9f);
            image.raycastTarget = false;
            var frame = plateGO.AddComponent<Outline>();
            frame.effectColor = new Color(0.1f, 0.9f, 1f);
            frame.effectDistance = new Vector2(5f, -5f);

            Font font = GameFont.Default;
            var panel = canvasGO.AddComponent<OnlineGridPanel>();
            panel.plate = plateGO;
            panel.title = MakeText(prt, "Title", font, 60, new Vector2(0f, 170f), new Vector2(960f, 90f), new Color(0.1f, 0.9f, 1f));
            panel.list = MakeText(prt, "Players", font, 40, new Vector2(0f, -40f), new Vector2(900f, 300f), Color.white);
            panel.list.verticalOverflow = VerticalWrapMode.Overflow;
            plateGO.SetActive(false);

            // Phones: the chase camera is behind the bike, so the panel goes onto the screen instead
            if (FlatMode.IsActive)
                FlatControls.MoveCanvasToScreen(canvas, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), 0.7f, 14,
                                                new Vector2(0f, 120f), 0.85f);
            return panel;
        }

        static Text MakeText(RectTransform parent, string name, Font font, int size, Vector2 position, Vector2 rectSize, Color color)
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
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
