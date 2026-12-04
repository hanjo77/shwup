using System;
using UnityEngine;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// Flat mode: a screen overlay canvas that follows the phone's orientation.
    /// - Landscape: 1080 units high (wider phones get more room at the sides).
    /// - Portrait: 1080 units wide (taller phones get more room at the top and bottom).
    /// So a button of 240 units is about the same size under the thumb either way.
    /// Everything goes into <see cref="SafeArea"/> (notch, Dynamic Island, rounded corners), which is refitted
    /// whenever the screen turns. Listeners of <see cref="LayoutChanged"/> move their elements for the new shape.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public class FlatScreenCanvas : MonoBehaviour
    {
        /// <summary>Short side of the screen in canvas units, in both orientations.</summary>
        public const float ShortSide = 1080f;

        public RectTransform SafeArea { get; private set; }
        public bool Portrait { get; private set; }

        /// <summary>Called with "portrait?" after the canvas has been refitted to a new screen shape (also once at the start).</summary>
        public event Action<bool> LayoutChanged;

        CanvasScaler scaler;
        int lastWidth = -1, lastHeight = -1;
        Rect lastSafe;

        /// <summary>Builds an overlay canvas with a safe area child.</summary>
        public static FlatScreenCanvas Create(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            return go.AddComponent<FlatScreenCanvas>();
        }

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            SafeArea = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
            SafeArea.SetParent(transform, false);
            Refit();
        }

        void Update()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafe) Refit();
        }

        /// <summary>Calls <paramref name="listener"/> now and on every later orientation change.</summary>
        public void Subscribe(Action<bool> listener)
        {
            LayoutChanged += listener;
            listener(Portrait);
        }

        void Refit()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            lastSafe = Screen.safeArea;
            Portrait = lastHeight > lastWidth;

            // Short side = 1080 units: match the height in landscape, the width in portrait
            scaler.referenceResolution = Portrait ? new Vector2(ShortSide, 1920f) : new Vector2(1920f, ShortSide);
            scaler.matchWidthOrHeight = Portrait ? 0f : 1f;

            if (lastWidth > 0 && lastHeight > 0)
            {
                SafeArea.anchorMin = new Vector2(lastSafe.xMin / lastWidth, lastSafe.yMin / lastHeight);
                SafeArea.anchorMax = new Vector2(lastSafe.xMax / lastWidth, lastSafe.yMax / lastHeight);
            }
            SafeArea.offsetMin = SafeArea.offsetMax = Vector2.zero;

            LayoutChanged?.Invoke(Portrait);
        }
    }
}
