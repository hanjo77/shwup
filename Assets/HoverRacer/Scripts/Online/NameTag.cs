using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// The other player's name floating above their bike in an online race (built at runtime by the
    /// <see cref="RaceManager"/>). Always turned towards the camera, grows a little with distance so it stays readable,
    /// fades out far away. Upright in the world, never tied to the camera's roll (VR comfort).
    /// Sizes and distances in the RaceProfile ("Online race").
    /// </summary>
    public class NameTag : MonoBehaviour
    {
        Text text;
        CanvasGroup group;
        Transform bike;
        float height, baseSize, maxDistance;

        public static NameTag Create(Transform bike, string name, Color color, RaceProfile profile)
        {
            var go = new GameObject("Name Tag", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            // Not a child of the bike: the bike leans and pitches, the tag stays upright
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(800f, 120f);

            var textGO = new GameObject("Name", typeof(RectTransform));
            textGO.transform.SetParent(rt, false);
            var trt = (RectTransform)textGO.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            var text = textGO.AddComponent<Text>();
            text.font = GameFont.Default;
            text.fontSize = 90;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = name;
            text.color = color;
            var outline = textGO.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(4f, -4f);

            var tag = go.AddComponent<NameTag>();
            tag.text = text;
            tag.group = go.GetComponent<CanvasGroup>();
            tag.bike = bike;
            tag.height = profile.nameTagHeight;
            tag.baseSize = profile.nameTagSize;
            tag.maxDistance = profile.nameTagMaxDistance;
            return tag;
        }

        void LateUpdate()
        {
            if (bike == null || !bike.gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 pos = bike.position + bike.up * height;
            Vector3 toTag = pos - cam.transform.position;
            float distance = toTag.magnitude;
            // Letters about baseSize m tall up close, a bit bigger further away (not fully constant: depth still reads)
            float size = baseSize * Mathf.Clamp(Mathf.Sqrt(Mathf.Max(1f, distance) / 10f), 1f, 3f);
            transform.position = pos;
            transform.localScale = Vector3.one * (size / 90f); // 90 = font size in canvas units
            if (toTag.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(toTag, Vector3.up);
            group.alpha = maxDistance <= 0f ? 1f : Mathf.Clamp01((maxDistance - distance) / (maxDistance * 0.2f));
        }

        /// <summary>The player changed their name meanwhile.</summary>
        public void SetName(string name)
        {
            if (text != null && text.text != name) text.text = name;
        }
    }
}
