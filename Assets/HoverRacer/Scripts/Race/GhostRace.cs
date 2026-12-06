using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// <summary>
    /// Records every lap of the player and keeps the fastest one as a "ghost" per track (see <see cref="GhostStore"/>).
    /// From the next lap on, a see-through copy of the bike drives that best lap next to you, so you can race your own record.
    /// The ghost starts together with each of your laps. It has no colliders and fades out when it is very close,
    /// so it never blocks your view. Added by the <see cref="RaceManager"/> at race start - no scene changes needed.
    /// </summary>
    public class GhostRace : MonoBehaviour
    {
        public RaceManager race;
        public HoverbikeController bike;

        [Tooltip("Seconds between two recorded poses. 0.1 = 10 per second (playback blends in between)")]
        [Range(0.02f, 0.5f)] public float sampleInterval = 0.1f;
        [Tooltip("Colour and see-through amount (alpha) of the ghost")]
        public Color ghostColor = new Color(0.35f, 0.9f, 1f, 0.35f);
        [Tooltip("Closer than this (m) the ghost is invisible, so it never sits in your face")]
        public float fadeNear = 2.5f;
        [Tooltip("From this distance (m) on the ghost has its full colour")]
        public float fadeFar = 10f;

        /// <summary>Lap time of the stored best lap in seconds, or -1 when there is none yet.</summary>
        public float BestGhostTime => best != null ? best.lapTime : -1f;

        string trackId, trackHash, bikeId;
        GhostData best;       // the lap that is shown
        GhostData recording;  // the lap being driven right now
        float nextSampleTime;
        GameObject ghostObject;
        Material ghostMaterial;
        readonly List<Mesh> bakedMeshes = new List<Mesh>(); // made by BakeMesh, destroyed with the ghost
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            if (race == null) race = GetComponent<RaceManager>();
            if (race == null || race.track == null || bike == null) { enabled = false; return; }

            // One ghost per track AND league: the leagues have different speed classes, so a ghost from
            // another league would drive away from you (or crawl). File name e.g. "starter@spark.ghost"
            trackId = GhostStore.IdFor(race.TrackId, race.League != null ? race.League.Id : null);
            trackHash = TrackJson.ComputeHash(TrackJson.Capture(race.track, race.track.GetComponent<PickupPadTrack>(), 0f, "", "", 0));
            bikeId = RaceSelection.Bike != null ? RaceSelection.Bike.Id : "";

            best = GhostStore.Load(trackId);
            if (best != null && best.trackHash != trackHash)
            {
                // The track was changed since the ghost was driven: the old line would cut through the air
                Debug.Log($"Ghost of '{trackId}' belongs to an older version of the track and is not shown.");
                best = null;
            }

            race.LapStarted += OnLapStarted;
            race.LapCompleted += OnLapCompleted;
            // Starting from the grid behind the line: recording begins when the line is crossed (LapStarted)
            if (!race.WaitingForStart) OnLapStarted();
        }

        void OnDestroy()
        {
            if (race != null)
            {
                race.LapStarted -= OnLapStarted;
                race.LapCompleted -= OnLapCompleted;
            }
            if (ghostObject != null) Destroy(ghostObject);
            if (ghostMaterial != null) Destroy(ghostMaterial);
            foreach (Mesh m in bakedMeshes) if (m != null) Destroy(m);
        }

        Transform Source => bike.visual != null ? bike.visual : bike.transform;

        void OnLapStarted()
        {
            recording = new GhostData { trackHash = trackHash, bikeId = bikeId };
            nextSampleTime = 0f;
            RecordSample(race.CurrentLapTime);
        }

        void OnLapCompleted(float lapTime)
        {
            if (recording == null) return;
            RecordSample(lapTime);
            recording.lapTime = lapTime;
            if (best == null || lapTime < best.lapTime)
            {
                best = recording;
                GhostStore.Save(trackId, best);
            }
            recording = null;
        }

        void RecordSample(float time)
        {
            Transform src = Source;
            recording.Add(time, src.position, src.rotation);
        }

        void Update()
        {
            float lapTime = race.CurrentLapTime;
            if (recording != null && !race.Finished && lapTime >= nextSampleTime)
            {
                RecordSample(lapTime);
                nextSampleTime = lapTime + sampleInterval;
            }
            UpdateGhost(lapTime);
        }

        void UpdateGhost(float lapTime)
        {
            bool show = best != null && GhostStore.ShowGhost && !race.Finished && !race.WaitingForStart && lapTime <= best.Duration;
            if (!show)
            {
                if (ghostObject != null) ghostObject.SetActive(false);
                return;
            }
            if (ghostObject == null) BuildGhost();
            ghostObject.SetActive(true);

            best.Evaluate(lapTime, out Vector3 pos, out Quaternion rot);
            ghostObject.transform.SetPositionAndRotation(pos, rot);

            // Fade by distance to the player
            float d = Vector3.Distance(pos, bike.transform.position);
            float k = Mathf.InverseLerp(fadeNear, fadeFar, d);
            Color c = ghostColor;
            c.a *= k;
            ghostMaterial.SetColor(BaseColorId, c);
        }

        // ---------------------------------------------------------------- Ghost model

        /// <summary>
        /// Copies the meshes of the player's bike (and rider) into one new object with the see-through material.
        /// Only LOD 0 is copied; the rider's skinned mesh is "baked" once in its current pose.
        /// </summary>
        void BuildGhost()
        {
            ghostMaterial = CreateGhostMaterial(ghostColor);
            Transform src = Source;
            ghostObject = new GameObject("Best Lap Ghost");
            Transform root = ghostObject.transform;
            root.SetPositionAndRotation(src.position, src.rotation);

            // Renderers of LOD 1, 2 ... are skipped (otherwise all LODs would be drawn on top of each other)
            var skip = new HashSet<Renderer>();
            foreach (LODGroup group in src.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = group.GetLODs();
                for (int i = 1; i < lods.Length; i++)
                    foreach (Renderer r in lods[i].renderers) if (r != null) skip.Add(r);
            }

            foreach (Renderer r in src.GetComponentsInChildren<Renderer>(false))
            {
                if (skip.Contains(r) || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                Mesh mesh = null;
                if (r is SkinnedMeshRenderer skinned)
                {
                    // The player's own head is hidden for the first-person view, but the ghost should have one
                    mesh = new Mesh { name = r.name + " (ghost)" };
                    skinned.BakeMesh(mesh, true);
                    bakedMeshes.Add(mesh);
                }
                else if (r is MeshRenderer && r.enabled && r.TryGetComponent(out MeshFilter filter))
                {
                    mesh = filter.sharedMesh;
                }
                if (mesh == null) continue;

                var part = new GameObject(r.name);
                part.transform.SetParent(root, false);
                part.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                // BakeMesh(useScale: true) already contains the scale of skinned meshes
                part.transform.localScale = r is SkinnedMeshRenderer ? Vector3.one : r.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = part.AddComponent<MeshRenderer>();
                var mats = new Material[mesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        /// <summary>
        /// The see-through material. Uses Resources/GhostMaterial when it exists (created by the editor, so the shader
        /// is surely in the Quest build); otherwise builds a transparent URP Unlit material in code.
        /// </summary>
        public static Material CreateGhostMaterial(Color color)
        {
            var template = Resources.Load<Material>("GhostMaterial");
            Material mat;
            if (template != null) mat = new Material(template);
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                mat = new Material(shader);
                MakeTransparent(mat);
            }
            mat.name = "Ghost (runtime)";
            mat.SetColor(BaseColorId, color);
            return mat;
        }

        /// <summary>Switches a URP Lit/Unlit material to alpha blending (the same as "Surface Type: Transparent" in the Inspector).</summary>
        public static void MakeTransparent(Material mat)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 2f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
