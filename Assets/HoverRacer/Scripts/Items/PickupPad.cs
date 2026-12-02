using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// One pickup pad, built by <see cref="PickupPadTrack"/>. It always holds the same extra and glows in its colour.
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
            if (owner.hoverDiamonds)
                pad.diamond = MakeVisual(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.9f, 0f),
                    Vector3.one * 0.45f, Quaternion.Euler(45f, 0f, 45f), glow);
            return pad;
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
