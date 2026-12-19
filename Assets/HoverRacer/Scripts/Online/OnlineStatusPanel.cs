using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// One line of text for the online race ("Looking for players 2/4", "Connection failed" ...), built at runtime:
    /// in VR and on desktop a small plate in front of the bike, on phones on the screen above the middle.
    /// </summary>
    public class OnlineStatusPanel : MonoBehaviour
    {
        Text text;
        GameObject plate;

        public void Show(string message)
        {
            if (text == null) return;
            bool visible = !string.IsNullOrEmpty(message);
            if (plate.activeSelf != visible) plate.SetActive(visible);
            if (visible && text.text != message) text.text = message;
        }

        public static OnlineStatusPanel Create(Transform bike)
        {
            var canvasGO = new GameObject("Online Status", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGO.transform.SetParent(bike, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGO.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rt = (RectTransform)canvasGO.transform;
            rt.sizeDelta = new Vector2(1000f, 110f);
            rt.localPosition = new Vector3(0f, 1.75f, 3.2f); // above the HUD, in front of the rider's eyes
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * 0.0016f;

            var plateGO = new GameObject("Plate", typeof(RectTransform));
            plateGO.transform.SetParent(rt, false);
            var prt = (RectTransform)plateGO.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = rt.sizeDelta;
            var image = plateGO.AddComponent<Image>();
            image.color = new Color(0.02f, 0.02f, 0.06f, 0.85f);
            image.raycastTarget = false;
            var frame = plateGO.AddComponent<Outline>();
            frame.effectColor = new Color(0.1f, 0.9f, 1f);
            frame.effectDistance = new Vector2(4f, -4f);

            var textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(prt, false);
            var trt = (RectTransform)textGO.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            var label = textGO.AddComponent<Text>();
            label.font = GameFont.Default;
            label.fontSize = 52;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            var panel = canvasGO.AddComponent<OnlineStatusPanel>();
            panel.text = label;
            panel.plate = plateGO;
            plateGO.SetActive(false);

            // Phones: the chase camera is behind the bike, so the line goes onto the screen instead
            if (FlatMode.IsActive)
                FlatControls.MoveCanvasToScreen(canvas, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), 0.8f, 14,
                                                new Vector2(0f, 360f), 0.8f);
            return panel;
        }
    }
}
