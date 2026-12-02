using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The Shockwave extra: hits every other bike within the radius at once (energy loss + short thrust cut,
    /// a shield takes it instead). AI bikes are also shoved sideways; the player's bike never is, because a
    /// sideways jolt would move the rider's view (VR comfort). Shows a quickly growing, fading ring.
    /// </summary>
    public class ShockwaveFx : MonoBehaviour
    {
        public float ringDuration = 0.4f;

        float radius, age;
        Material ring;
        Color color;

        static readonly System.Collections.Generic.List<HoverbikeController> Bikes = new System.Collections.Generic.List<HoverbikeController>();
        static readonly System.Collections.Generic.List<float> Totals = new System.Collections.Generic.List<float>();

        /// <param name="shove">Sideways shove for hit AI bikes (m/s)</param>
        public static void Fire(HoverbikeController user, ItemDefinition item, RaceManager race, Material ringMaterial, float shove)
        {
            Vector3 centre = user.transform.position;
            if (race != null)
            {
                race.GetRacers(Bikes, Totals);
                foreach (HoverbikeController other in Bikes)
                {
                    if (other == null || other == user) continue;
                    Vector3 away = other.transform.position - centre;
                    if (away.magnitude > item.range) continue;
                    bool shielded = other.Items != null && other.Items.ShieldActive;
                    SeekerMissile.ApplyHit(other, item, other.transform.position);
                    if (!shielded && other.input is AIDriver && other.TryGetComponent(out Rigidbody rb))
                    {
                        Vector3 side = Vector3.Project(away, other.transform.right).normalized;
                        rb.AddForce(side * shove, ForceMode.VelocityChange);
                    }
                }
            }

            // The visible ring
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Shockwave";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(centre, user.transform.rotation);
            var fx = go.AddComponent<ShockwaveFx>();
            fx.radius = Mathf.Max(1f, item.range);
            fx.color = item.color;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.enabled = ringMaterial != null; // no material = no ring (better than Unity's default white)
            if (ringMaterial != null)
            {
                fx.ring = new Material(ringMaterial);
                r.sharedMaterial = fx.ring;
            }
            fx.Update();
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / ringDuration);
            float d = Mathf.Lerp(2f, radius * 2f, 1f - (1f - k) * (1f - k)); // fast start, eases out
            transform.localScale = new Vector3(d, 0.15f, d);
            if (ring != null) ring.SetColor("_BaseColor", color * (1f - k));
            if (k >= 1f) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (ring != null) Destroy(ring);
        }
    }
}
