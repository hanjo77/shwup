using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Small glowing model of the chosen track in the menu, turning slowly like the bike on its turntable.
    /// Drawn from the <see cref="TrackLayout"/> baked into each <see cref="TrackDefinition"/>
    /// ("HoverRacer/Bake Track Models for Menu"), so no track scene has to be loaded - cheap on Quest.
    /// When the track changes, the old model fades out while the new one fades in.
    /// The player can turn it by hand (sideways drag) and tip it over its x axis (up/down drag): finger or mouse drag (<see cref="DesktopMenuPointer"/>) or the VR laser
    /// with trigger/grip held (<see cref="MenuPointer"/>). A flick keeps it turning; it then slows down and,
    /// after a short pause, goes back to the slow automatic spin.
    /// </summary>
    public class TrackHologram : MonoBehaviour
    {
        [Header("Look")]
        [Tooltip("Size of the longest side of the model (m)")]
        [Min(0.1f)] public float size = 1.6f;
        [Tooltip("Road surface (see-through)")]
        public Color roadColor = new Color(0.1f, 0.9f, 1f, 0.3f);
        [Tooltip("Side walls")]
        public Color edgeColor = new Color(1f, 0.15f, 0.75f, 0.9f);
        [Tooltip("Height of the side walls in track metres (before shrinking)")]
        public float wallHeight = 2.5f;
        [Tooltip("Heights are stretched by this, so flat tracks still show their hills and crossings")]
        [Range(1f, 4f)] public float heightBoost = 1.5f;
        [Tooltip("Opacity of the model while the chosen track is locked")]
        [Range(0f, 1f)] public float lockedAlpha = 0.35f;

        [Header("Motion")]
        [Tooltip("Turning speed (degrees per second)")]
        public float spinSpeed = 12f;
        [Tooltip("Tilt towards the viewer (degrees), so you look onto the track from above")]
        [Range(0f, 80f)] public float tilt = 30f;
        [Tooltip("Cross-fade time when the track changes (s)")]
        [Range(0.05f, 2f)] public float fadeTime = 0.4f;

        [Header("Turning by hand")]
        [Tooltip("Players can grab and turn the model (finger, mouse, VR laser)")]
        public bool draggable = true;
        [Tooltip("Grab area around the model, as a share of its size (1 = a ball as big as the model)")]
        [Range(0.5f, 2f)] public float grabArea = 1.15f;
        [Tooltip("Turn per drag: 1 = the point you grabbed follows the finger/laser like on a real turntable")]
        [Range(0.2f, 4f)] public float dragGain = 1f;
        [Tooltip("Fastest flick after letting go (degrees per second). Kept low for VR comfort")]
        public float maxFlickSpeed = 360f;
        [Tooltip("How quickly a flick slows down (s, larger = longer)")]
        [Range(0.05f, 3f)] public float flickDamping = 0.6f;
        [Tooltip("Seconds after letting go before the slow automatic spin starts again")]
        [Min(0f)] public float resumeDelay = 2.5f;
        [Tooltip("Up/down drag tips the model over its sideways axis (x): the tilt may go from this...")]
        [Range(-90f, 90f)] public float minTilt = -30f;
        [Tooltip("...to this (90 = seen straight from above)")]
        [Range(-90f, 90f)] public float maxTilt = 90f;
        [Tooltip("Seconds the tilt needs to drift back to 'Tilt' after letting go (after Resume Delay). 0 = stays where the player left it")]
        [Min(0f)] public float tiltReturnTime = 0f;

        class Model
        {
            public Transform transform;
            public Material road, edge;
            public float alpha, target;
            public Mesh mesh;
        }

        readonly List<Model> models = new List<Model>();
        TrackDefinition shown;
        bool shownLocked;
        float spin;

        // Turning by hand
        static readonly List<TrackHologram> active = new List<TrackHologram>();
        object dragOwner;
        float grabDistance;
        Vector3 lastGrabPoint;
        float spinVelocity, releaseTime = -100f;
        float tiltOffset; // added to 'tilt' by up/down drags

        /// <summary>Tilt towards the viewer right now: the Inspector value plus what the player dragged.</summary>
        public float CurrentTilt => Mathf.Clamp(tilt + tiltOffset, Mathf.Min(minTilt, tilt), Mathf.Max(maxTilt, tilt));

        /// <summary>True while a pointer holds the model.</summary>
        public bool Dragging => dragOwner != null;

        void Awake() => spinVelocity = spinSpeed;

        void OnEnable() { if (!active.Contains(this)) active.Add(this); }

        void OnDisable()
        {
            active.Remove(this);
            dragOwner = null;
        }

        /// <summary>Radius of the grab ball in world metres (follows the stage scaling on phones).</summary>
        float GrabRadius => Mathf.Max(0.01f, size * 0.5f * grabArea * transform.lossyScale.x);

        bool Grabbable => draggable && isActiveAndEnabled && shown != null && models.Count > 0 && models[models.Count - 1].target > 0f;

        /// <summary>
        /// Tries to grab a shown track model with this ray (nearest one wins). <paramref name="distance"/> is
        /// where the ray holds it, for the VR laser length. Call <see cref="Drag"/> every frame while held.
        /// </summary>
        public static TrackHologram TryGrab(Ray ray, object owner, out float distance)
        {
            TrackHologram best = null;
            distance = float.MaxValue;
            foreach (TrackHologram h in active)
            {
                if (!h.Grabbable || h.Dragging) continue;
                if (RaySphere(ray, h.transform.position, h.GrabRadius, out float d) && d < distance)
                {
                    best = h;
                    distance = d;
                }
            }
            if (best == null) return null;
            // Hold the ray at the depth of the model's centre: sideways moves there turn it like a turntable
            best.dragOwner = owner;
            best.grabDistance = Mathf.Max(0.05f, Vector3.Dot(best.transform.position - ray.origin, ray.direction.normalized));
            best.lastGrabPoint = ray.origin + ray.direction.normalized * best.grabDistance;
            best.spinVelocity = 0f;
            distance = best.grabDistance;
            return best;
        }

        /// <summary>Turns the held model with the new pointer ray. Returns the laser length.</summary>
        public float Drag(object owner, Ray ray)
        {
            if (owner != dragOwner) return grabDistance;
            if (!Grabbable) { Release(owner); return grabDistance; } // menu page changed or model hidden
            Vector3 point = ray.origin + ray.direction.normalized * grabDistance;
            // Sideways move along the model's own right axis (it always faces the viewer) turns it,
            // an up/down move tips it over that axis like a trackball (up = near side rises, less seen from above)
            float sideways = Vector3.Dot(point - lastGrabPoint, transform.right);
            float upwards = Vector3.Dot(point - lastGrabPoint, Vector3.up);
            lastGrabPoint = point;
            float radius = size * 0.5f * transform.lossyScale.x;
            float degrees = DragDegrees(sideways, radius, dragGain);
            spin += degrees;
            tiltOffset = Mathf.Clamp(tilt + tiltOffset + DragDegrees(upwards, radius, dragGain),
                                     Mathf.Min(minTilt, tilt), Mathf.Max(maxTilt, tilt)) - tilt;
            // Smoothed speed, for the flick when letting go
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            spinVelocity = Mathf.Lerp(spinVelocity, degrees / dt, 0.5f);
            return grabDistance;
        }

        /// <summary>Lets go of the model; it keeps the flick speed and slows down.</summary>
        public void Release(object owner)
        {
            if (owner != dragOwner) return;
            dragOwner = null;
            spinVelocity = Mathf.Clamp(spinVelocity, -maxFlickSpeed, maxFlickSpeed);
            releaseTime = Time.unscaledTime;
        }

        /// <summary>
        /// Degrees to turn for a sideways move of the grabbed point: the near rim of a turntable with this
        /// radius follows the move. Moving right turns the near side to the right (negative yaw in Unity).
        /// </summary>
        public static float DragDegrees(float sideways, float radius, float gain)
        {
            if (radius <= 0f) return 0f;
            return -sideways / radius * Mathf.Rad2Deg * gain;
        }

        /// <summary>Ray against a ball: true and the distance to the first touch if they meet in front of the ray.</summary>
        public static bool RaySphere(Ray ray, Vector3 centre, float radius, out float distance)
        {
            Vector3 dir = ray.direction.normalized;
            Vector3 toCentre = centre - ray.origin;
            float along = Vector3.Dot(toCentre, dir);
            float missSqr = toCentre.sqrMagnitude - along * along;
            distance = 0f;
            if (missSqr > radius * radius) return false;
            float half = Mathf.Sqrt(radius * radius - missSqr);
            distance = along - half;
            if (distance < 0f) distance = along + half; // ray starts inside the ball
            return distance >= 0f;
        }

        /// <summary>Shows this track (cross-fades from the one shown before). Null hides the model.</summary>
        public void Show(TrackDefinition track, bool locked)
        {
            if (track == shown && locked == shownLocked && models.Count > 0 && models[models.Count - 1].target > 0f) return;
            foreach (Model m in models) m.target = 0f; // fade out what is there
            shown = track;
            shownLocked = locked;
            if (track == null || track.layout == null || !track.layout.IsValid) return;
            Model model = Build(track.layout);
            model.target = locked ? lockedAlpha : 1f;
            models.Add(model);
        }

        /// <summary>Fades the model out (other menu pages).</summary>
        public void Hide()
        {
            foreach (Model m in models) m.target = 0f;
            shown = null;
        }

        void Update()
        {
            // Face the viewer, tilted back so the far side rises; the model turns around its own up axis
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 toViewer = Vector3.ProjectOnPlane(cam.transform.position - transform.position, Vector3.up);
                if (toViewer.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(-toViewer, Vector3.up) * Quaternion.Euler(-CurrentTilt, 0f, 0f);
            }
            if (!Dragging)
            {
                // After a flick: slow down, wait a moment, then back to the slow automatic spin
                bool resumed = Time.unscaledTime - releaseTime >= resumeDelay;
                float goal = resumed ? spinSpeed : 0f;
                spinVelocity = Mathf.Lerp(spinVelocity, goal, 1f - Mathf.Exp(-Time.unscaledDeltaTime / flickDamping));
                spin += spinVelocity * Time.unscaledDeltaTime;
                if (tiltReturnTime > 0f && resumed)
                    tiltOffset = Mathf.Lerp(tiltOffset, 0f, 1f - Mathf.Exp(-Time.unscaledDeltaTime / tiltReturnTime));
            }

            float step = Time.deltaTime / Mathf.Max(0.01f, fadeTime);
            for (int i = models.Count - 1; i >= 0; i--)
            {
                Model m = models[i];
                m.alpha = Mathf.MoveTowards(m.alpha, m.target, step);
                if (m.alpha <= 0f && m.target <= 0f)
                {
                    Destroy(m.transform.gameObject);
                    Destroy(m.road);
                    Destroy(m.edge);
                    Destroy(m.mesh);
                    models.RemoveAt(i);
                    continue;
                }
                SetAlpha(m.road, roadColor, m.alpha);
                SetAlpha(m.edge, edgeColor, m.alpha);
                m.transform.localRotation = Quaternion.Euler(0f, spin, 0f);
                // Grows in while fading in, shrinks a little while fading out
                m.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(m.alpha / Mathf.Max(0.01f, m.target > 0f ? m.target : 1f)));
            }
        }

        static void SetAlpha(Material material, Color color, float alpha)
        {
            color.a *= alpha;
            material.SetColor("_BaseColor", color);
            material.color = color;
        }

        Model Build(TrackLayout layout)
        {
            var go = new GameObject("Track Model", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            Mesh mesh = TrackHologramMesh.Build(layout, size, wallHeight, heightBoost);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            Material road = MakeMaterial(roadColor);
            Material edge = MakeMaterial(edgeColor);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { road, edge };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var model = new Model { transform = go.transform, road = road, edge = edge, mesh = mesh, alpha = 0f };
            SetAlpha(road, roadColor, 0f);
            SetAlpha(edge, edgeColor, 0f);
            return model;
        }

        static Material MakeMaterial(Color color)
        {
            // Same see-through URP Unlit as the ghost (Resources/GhostMaterial keeps the shader in the Quest build)
            Material m = GhostRace.CreateGhostMaterial(color);
            m.name = "Track Model (runtime)";
            m.SetFloat("_Cull", 0f); // both sides: the model turns
            return m;
        }

        void OnDestroy()
        {
            foreach (Model m in models)
            {
                if (m.road != null) Destroy(m.road);
                if (m.edge != null) Destroy(m.edge);
                if (m.mesh != null) Destroy(m.mesh);
            }
        }
    }

    /// <summary>Builds the model mesh from a <see cref="TrackLayout"/>: submesh 0 = road surface, submesh 1 = side walls.</summary>
    public static class TrackHologramMesh
    {
        public static Mesh Build(TrackLayout layout, float size, float wallHeight, float heightBoost)
        {
            int n = layout.centre.Length;
            // Centre the model and shrink it so its longest side is 'size'
            Bounds bounds = new Bounds(layout.centre[0], Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                bounds.Encapsulate(layout.centre[i] + layout.right[i]);
                bounds.Encapsulate(layout.centre[i] - layout.right[i]);
            }
            float longest = Mathf.Max(bounds.size.x, bounds.size.z, bounds.size.y * heightBoost, 1f);
            float scale = size / longest;
            Vector3 Map(Vector3 p)
            {
                Vector3 local = p - bounds.center;
                local.y *= heightBoost;
                return local * scale;
            }

            var vertices = new List<Vector3>();
            var roadTris = new List<int>();
            var edgeTris = new List<int>();
            int segments = layout.closed ? n : n - 1;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = layout.centre[i], r = layout.right[i], u = layout.up[i].normalized * wallHeight;
                vertices.Add(Map(c - r));     // 0 left edge
                vertices.Add(Map(c + r));     // 1 right edge
                vertices.Add(Map(c - r + u)); // 2 left wall top
                vertices.Add(Map(c + r + u)); // 3 right wall top
            }
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % n;
                if (!layout.road[i] || !layout.road[j]) continue; // jump gap: no road
                int a = i * 4, b = j * 4;
                Quad(roadTris, a + 0, a + 1, b + 1, b + 0);
                Quad(edgeTris, a + 0, a + 2, b + 2, b + 0);
                Quad(edgeTris, a + 1, b + 1, b + 3, a + 3);
            }
            var mesh = new Mesh { name = "Track Model" };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(roadTris, 0);
            mesh.SetTriangles(edgeTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Quad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }
    }
}
