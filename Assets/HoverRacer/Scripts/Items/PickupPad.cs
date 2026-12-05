using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// One pickup pad, built by <see cref="PickupPadTrack"/>. It always holds the same extra, glows in its colour
    /// and shows the extra's icon (floating above it and painted on the plate).
    /// A trigger box above the road: a bike with an empty slot that flies through gets the extra,
    /// then the pad stays dark for a few seconds.
    /// The trigger is ignored by the bikes' hover raycasts (QueryTriggerInteraction.Ignore).
    /// </summary>
    public class PickupPad : MonoBehaviour
    {
        PickupPadTrack owner;
        ItemDefinition item;
        Material glow;
        MeshRenderer plate, diamond;
        SpriteRenderer floatingIcon, decal;
        float emptyUntil = -1f;

        public bool IsEmpty => Time.time < emptyUntil;

        public ItemDefinition Item => item;

        public static PickupPad Create(PickupPadTrack owner, Transform parent, Pose pose, ItemDefinition item, Material glow)
        {
            var go = new GameObject("Pickup Pad " + item.name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pose.position, pose.rotation);

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(owner.padSize.x, owner.triggerHeight, owner.padSize.y);
            box.center = new Vector3(0f, owner.triggerHeight * 0.5f, 0f);

            var pad = go.AddComponent<PickupPad>();
            pad.owner = owner;
            pad.item = item;
            pad.glow = glow;
            pad.plate = MakeVisual(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.06f, 0f),
                new Vector3(owner.padSize.x, 0.04f, owner.padSize.y), Quaternion.identity, glow);
            Sprite icon = ItemIcons.For(item);
            if (owner.hoverDiamonds)
            {
                if (icon != null)
                    pad.floatingIcon = MakeIcon("Icon", go.transform, icon, new Vector3(0f, owner.iconHeight, 0f),
                        Quaternion.identity, owner.iconSize, item.color);
                else
                    pad.diamond = MakeVisual(PrimitiveType.Cube, go.transform, new Vector3(0f, owner.iconHeight, 0f),
                        Vector3.one * 0.45f, Quaternion.Euler(45f, 0f, 45f), glow);
            }
            // Lying on the plate, top of the icon pointing along the track (readable while riding at it)
            if (owner.padDecals && icon != null)
                pad.decal = MakeIcon("Decal", go.transform, icon, new Vector3(0f, 0.09f, 0f), Quaternion.Euler(90f, 0f, 0f),
                    Mathf.Min(owner.padSize.x, owner.padSize.y) * 0.8f, owner.decalColor);
            return pad;
        }

        /// <summary>A sprite of <paramref name="size"/> metres (sprites render from both sides).</summary>
        static SpriteRenderer MakeIcon(string name, Transform parent, Sprite sprite, Vector3 pos, Quaternion rot, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            float spriteSize = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            go.transform.localScale = Vector3.one * (spriteSize > 0f ? size / spriteSize : 1f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = color;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        static MeshRenderer MakeVisual(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject v = GameObject.CreatePrimitive(type);
            Destroy(v.GetComponent<Collider>()); // only the trigger box counts
            v.transform.SetParent(parent, false);
            v.transform.localPosition = pos;
            v.transform.localRotation = rot;
            v.transform.localScale = scale;
            var r = v.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        void Update()
        {
            bool empty = IsEmpty;
            Material m = empty ? owner.EmptyMaterial : glow;
            if (plate != null && plate.sharedMaterial != m) plate.sharedMaterial = m;
            if (diamond != null)
            {
                if (diamond.enabled == empty) diamond.enabled = !empty;
                // Turn around the pad's up axis; this is an object in the world, the camera stays still
                diamond.transform.Rotate(transform.up, 90f * Time.deltaTime, Space.World);
            }
            if (floatingIcon != null)
            {
                if (floatingIcon.enabled == empty) floatingIcon.enabled = !empty;
                if (!empty) FaceCamera(floatingIcon.transform);
            }
            if (decal != null)
            {
                Color c = owner.decalColor;
                if (empty) c.a *= 0.2f;
                decal.color = c;
            }
        }

        /// <summary>
        /// Turns the floating icon around the pad's up axis towards the camera, so it is never seen edge-on or mirrored.
        /// An object in the world turns; the camera itself is never moved.
        /// </summary>
        void FaceCamera(Transform icon)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 up = transform.up;
            Vector3 toCam = Vector3.ProjectOnPlane(cam.transform.position - icon.position, up);
            if (toCam.sqrMagnitude < 1e-4f) return;
            // A sprite shows its front towards -Z, so its forward points away from the camera
            icon.rotation = Quaternion.LookRotation(-toCam, up);
        }

        void OnTriggerEnter(Collider other) => TryHandOut(other);
        // A bike that arrives with a full slot and uses it while still on the pad gets the next extra
        void OnTriggerStay(Collider other) => TryHandOut(other);

        void TryHandOut(Collider other)
        {
            if (IsEmpty || owner == null || item == null) return;
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null || !rb.TryGetComponent(out HoverbikeController bike) || bike.Items == null) return;
            if (bike.Items.Held != null) return;
            if (bike.Items.TryGive(item)) emptyUntil = Time.time + owner.RefillTime;
        }
    }
}
