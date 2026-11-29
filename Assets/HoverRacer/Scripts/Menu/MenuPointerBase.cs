using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Shared logic for everything that can point at a <see cref="MenuButton"/>:
    /// cast a ray, keep track of the hovered button, click it when asked.
    /// </summary>
    public abstract class MenuPointerBase : MonoBehaviour
    {
        [Tooltip("How far the pointer reaches (m)")]
        public float maxDistance = 20f;
        [Tooltip("Layers the pointer ray can hit")]
        public LayerMask layers = ~0;

        protected MenuButton Hovered { get; private set; }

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

        protected void ClearHover()
        {
            if (Hovered != null) Hovered.SetHover(false);
            Hovered = null;
        }

        protected virtual void OnHoverEnter() { }
        protected virtual void OnClick() { }
        protected virtual void OnDisable() => ClearHover();
    }
}
