using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Shared logic for everything that can point at a <see cref="MenuButton"/>:
    /// cast a ray, keep track of the hovered button, click it when asked,
    /// and grab and turn a menu model (<see cref="MenuSpinner"/>: track model, bike) when the press did not land on a button.
    /// </summary>
    public abstract class MenuPointerBase : MonoBehaviour
    {
        [Tooltip("How far the pointer reaches (m)")]
        public float maxDistance = 20f;
        [Tooltip("Layers the pointer ray can hit")]
        public LayerMask layers = ~0;

        protected MenuButton Hovered { get; private set; }

        MenuSpinner dragged;

        /// <summary>Casts the ray, updates hover and clicks on <paramref name="clickPressed"/>. Returns the hit distance.</summary>
        protected float UpdatePointer(Ray ray, bool clickPressed)
        {
            MenuButton target = null;
            float distance = maxDistance;
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, layers, QueryTriggerInteraction.Collide))
            {
                target = hit.collider.GetComponentInParent<MenuButton>();
                distance = hit.distance;
            }
            if (target != null && !target.isActiveAndEnabled) target = null;

            if (target != Hovered)
            {
                if (Hovered != null) Hovered.SetHover(false);
                Hovered = target;
                if (Hovered != null)
                {
                    Hovered.SetHover(true);
                    OnHoverEnter();
                }
            }

            if (clickPressed && Hovered != null)
            {
                OnClick();
                Hovered.Click();
            }
            return distance;
        }

        /// <summary>
        /// While a menu model is held: turns it with the ray and returns true (skip the buttons then).
        /// Lets go as soon as <paramref name="held"/> is false. <paramref name="distance"/> becomes the laser length.
        /// </summary>
        protected bool UpdateDrag(Ray ray, bool held, ref float distance)
        {
            if (dragged == null) return false;
            if (held && dragged.Dragging) distance = dragged.Drag(this, ray);
            if (!held || !dragged.Dragging) // let go, or the model went away
            {
                ReleaseDrag();
                return false;
            }
            return true;
        }

        /// <summary>A press that hit no button: grab a menu model (track, bike) under the ray, if there is one.</summary>
        protected bool TryStartDrag(Ray ray, ref float distance)
        {
            if (Hovered != null || dragged != null) return false; // buttons come first
            MenuSpinner model = MenuSpinner.TryGrab(ray, this, out float d);
            if (model == null) return false;
            dragged = model;
            distance = d;
            OnGrab();
            return true;
        }

        protected void ReleaseDrag()
        {
            if (dragged != null) dragged.Release(this);
            dragged = null;
        }

        protected void ClearHover()
        {
            if (Hovered != null) Hovered.SetHover(false);
            Hovered = null;
        }

        protected virtual void OnHoverEnter() { }
        protected virtual void OnClick() { }
        protected virtual void OnGrab() { }

        protected virtual void OnDisable()
        {
            ClearHover();
            ReleaseDrag();
        }
    }
}
