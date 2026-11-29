using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HoverRacer
{
    /// <summary>
    /// A button on a world-space menu that works with VR controller rays and the mouse.
    /// Instead of Unity's EventSystem it uses a plain BoxCollider: the pointers (<see cref="MenuPointerBase"/>)
    /// shoot a physics ray, and whatever MenuButton they hit gets hovered and clicked.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class MenuButton : MonoBehaviour
    {
        public Image background;
        public Text label;
        [Tooltip("Optional outline effect on the background, recoloured when selected")]
        public Outline frame;

        [Header("Colours")]
        // Opaque on purpose: the Outline effect draws shifted copies behind the background,
        // which would shine through a transparent background
        public Color backgroundNormal = new Color(0.03f, 0.04f, 0.09f, 1f);
        public Color backgroundHover = new Color(0.04f, 0.32f, 0.38f, 1f);
        public Color backgroundSelected = new Color(0.32f, 0.04f, 0.25f, 1f);
        public Color labelNormal = new Color(0.1f, 0.9f, 1f);
        public Color labelHover = Color.white;
        public Color frameNormal = new Color(0.1f, 0.9f, 1f);
        public Color frameSelected = new Color(1f, 0.15f, 0.75f);

        [Tooltip("Called when the button is clicked (trigger or left mouse button)")]
        public UnityEvent onClick = new UnityEvent();

        /// <summary>Stays highlighted, e.g. the currently chosen language.</summary>
        public bool Selected
        {
            get => selected;
            set { selected = value; Refresh(); }
        }

        bool selected;
        int hoverCount; // both hands can point at the same button

        void Awake() => FitColliderToRect();

        void OnEnable() => Refresh();

        void OnDisable()
        {
            hoverCount = 0; // a hidden button is never hovered
            Refresh();
        }

        /// <summary>Makes the collider exactly as big as the button's rectangle.</summary>
        public void FitColliderToRect()
        {
            var rt = transform as RectTransform;
            if (rt == null) return;
            var box = GetComponent<BoxCollider>();
            box.size = new Vector3(rt.rect.width, rt.rect.height, 10f);
            box.center = rt.rect.center;
        }

        public void SetHover(bool hover)
        {
            hoverCount = Mathf.Max(0, hoverCount + (hover ? 1 : -1));
            Refresh();
        }

        public void Click() => onClick.Invoke();

        void Refresh()
        {
            bool hover = hoverCount > 0;
            if (background != null)
                background.color = hover ? backgroundHover : selected ? backgroundSelected : backgroundNormal;
            if (label != null)
                label.color = hover || selected ? labelHover : labelNormal;
            if (frame != null)
                frame.effectColor = selected ? frameSelected : frameNormal;
        }
    }
}
