using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// One selectable hoverbike: its look (a model prefab) and its handling (a <see cref="HoverbikeProfile"/>).
    /// Both are optional - an empty field keeps what the race scene already has, so a bike can be
    /// "same look, different handling" or "new look, same handling".
    /// Create one with Assets > Create > HoverRacer > Bike Definition and drag it into the <see cref="ContentCatalog"/>:
    /// into "Bikes" for the player's choice, into "Opponent Bikes" for the AI opponents (or both).
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Bike Definition", fileName = "NewBike")]
    public class BikeDefinition : ScriptableObject
    {
        /// <summary>Name of the child object that holds a swapped-in model (so it can be found and replaced again).</summary>
        public const string ModelObjectName = "Model (from Bike Definition)";
        /// <summary>Name of the child object that holds the rider.</summary>
        public const string RiderObjectName = "Rider (from Bike Definition)";
        /// <summary>Material property the paint colour goes into (see the "HoverRacer/Bike Paint" shader).</summary>
        public const string PaintColorProperty = "_PaintColor";
        static readonly int PaintColorId = Shader.PropertyToID(PaintColorProperty);

        [Tooltip("Stable id used to remember the player's choice. Empty = the asset name")]
        public string id;

        [Header("Shown in the menu")]
        [Tooltip("Name shown in the track menu (used when 'Name Key' is empty or unknown)")]
        public string displayName = "New Bike";
        [Tooltip("Optional StringTable key for a translated name, e.g. 'bike.default.name'")]
        public string nameKey;

        [Header("Look and handling")]
        [Tooltip("Model shown instead of the placeholder bike. Point it forward along +Z, origin at the bike's centre. " +
                 "Colliders and rigidbodies inside are removed (the bike's own box collider does the physics). Empty = keep the scene's model")]
        public GameObject modelPrefab;
        [Tooltip("Handling values. Empty = keep the scene's profile")]
        public HoverbikeProfile profile;

        [Header("Paint (models with the 'HoverRacer/Bike Paint' shader)")]
        [Tooltip("ZX Spectrum colour of the paint areas. Several Bike Definitions can share one model with different colours")]
        public SpectrumColor paintColor = SpectrumColor.Red;
        [Tooltip("BRIGHT version of the colour (100 % instead of about 84 %)")]
        public bool paintBright = true;

        [Header("Rider")]
        [Tooltip("Who rides this bike (opponents and, unless switched off in the options, the player). Empty = nobody")]
        public RiderDefinition rider;
        [Tooltip("Moves the rider on this bike (m, bike space). The rider model is made for the Airbolt's seat")]
        public Vector3 riderOffset = Vector3.zero;
        [Tooltip("Put the hands onto the grips below. Off = keep the hands where the rider model has them")]
        public bool riderUsesGrips = true;
        [Tooltip("Where the LEFT wrist goes (m, bike space: x right, y up, z forward)")]
        public Vector3 leftGrip = new Vector3(-0.3f, 0.11f, 0.2f);
        [Tooltip("Where the RIGHT wrist goes (m, bike space)")]
        public Vector3 rightGrip = new Vector3(0.3f, 0.11f, 0.2f);

        [Header("Lamps")]
        [Tooltip("Where the model's headlights and tail lights are (m, model space: x right, y up, z forward). The game puts " +
                 "real lights there (BikeLights; colours and brightness in the Race Profile, on/off in the options)")]
        public BikeLamps lamps = BikeLamps.Airbolt;

        public Color PaintColor => SpectrumPalette.ToColor(paintColor, paintBright);

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => TrackDefinition.Localized(nameKey, displayName);

        /// <summary>Puts this bike's profile and model onto a bike (player or AI; called by the RaceManager at race start).</summary>
        public void ApplyTo(HoverbikeController bike)
        {
            if (bike == null) return;
            // Only change bikes that live in the scene: a reference to a prefab asset (e.g. a prefab dragged from the
            // Project window into a list or into the "Visual" field) would permanently change the asset itself
            if (!IsSceneObject(bike.gameObject))
            {
                Debug.LogWarning($"[HoverRacer] Bike Definition '{name}' was not applied: '{bike.name}' is a prefab asset, not an object in the scene. " +
                                 "Drag the bike from the Hierarchy (not from the Project window) into the RaceManager's lists.", bike);
                return;
            }
            if (profile != null) bike.profile = profile;
            if (bike.visual == null) return;
            if (!IsSceneObject(bike.visual.gameObject))
            {
                Debug.LogWarning($"[HoverRacer] Model of Bike Definition '{name}' was not shown on '{bike.name}': its 'Visual' field points to a prefab asset. " +
                                 "Drag the bike's own 'Visual' child from the Hierarchy into the HoverbikeController's 'Visual' field.", bike);
                return;
            }
            ShowModel(bike.visual, modelPrefab, PaintColor);

            // The player's own rider (BikeInput with a VR camera) can be switched off in the options
            HeadPoseTracker playerHead = bike.input is BikeInput playerInput ? playerInput.head : null;
            bool isPlayer = bike.input is BikeInput;
            RiderDefinition who = isPlayer && !RiderSettings.ShowPlayerBody ? null : rider;
            ShowRider(bike.visual, who, this, bike.input, isPlayer ? playerHead : null);
        }

        /// <summary>
        /// Puts <paramref name="riderDefinition"/> onto the bike whose visual model is <paramref name="root"/>
        /// (replacing an earlier rider; null removes it). <paramref name="mount"/> gives the seat offset, grips and paint.
        /// <paramref name="playerHead"/> is set only for the player's own rider (arms follow the controllers, head hidden).
        /// </summary>
        public static RiderRig ShowRider(Transform root, RiderDefinition riderDefinition, BikeDefinition mount,
                                         BikeControls controls = null, HeadPoseTracker playerHead = null)
        {
            if (root == null || !IsSceneObject(root.gameObject)) return null;
            var oldRiders = new System.Collections.Generic.List<GameObject>();
            foreach (Transform child in root)
                if (child.name == RiderObjectName) oldRiders.Add(child.gameObject);
            foreach (GameObject old in oldRiders)
            {
                old.name += " (removed)"; // Destroy() only happens at the end of the frame
                old.SetActive(false);
                DestroySafe(old);
            }
            if (riderDefinition == null || riderDefinition.modelPrefab == null) return null;

            GameObject model = Instantiate(riderDefinition.modelPrefab, root, false);
            model.name = RiderObjectName;
            model.transform.localPosition = mount != null ? mount.riderOffset : Vector3.zero;
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) DestroySafe(c);
            foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true)) DestroySafe(rb);
            Color? suit = riderDefinition.SuitColor(mount != null ? mount.PaintColor : Color.white);
            if (suit.HasValue) ApplyPaint(model, suit.Value);

            var rig = model.AddComponent<RiderRig>();
            bool grips = mount != null && mount.riderUsesGrips;
            rig.Setup(riderDefinition, root, controls, playerHead,
                      grips ? mount.leftGrip : (Vector3?)null, grips ? mount.rightGrip : (Vector3?)null);
            return rig;
        }

        /// <summary>
        /// Shows <paramref name="prefab"/> under <paramref name="root"/> instead of root's other children and root's own renderer
        /// (the AI bikes draw their placeholder directly on "Visual"). They are only hidden, so null brings the original model back.
        /// <paramref name="paint"/> recolours the paint areas of the model (null = keep the material's own colour).
        /// </summary>
        public static void ShowModel(Transform root, GameObject prefab, Color? paint = null)
        {
            if (root == null || !IsSceneObject(root.gameObject)) return;
            Renderer own = root.GetComponent<Renderer>();
            if (own != null) own.enabled = prefab == null;
            // Remove an earlier swapped-in model, show/hide the original children
            var oldModels = new System.Collections.Generic.List<GameObject>();
            foreach (Transform child in root)
            {
                if (child.name == ModelObjectName) oldModels.Add(child.gameObject);
                else if (!child.name.StartsWith(RiderObjectName)) child.gameObject.SetActive(prefab == null);
            }
            foreach (GameObject old in oldModels)
            {
                old.name += " (removed)"; // Destroy() only happens at the end of the frame
                old.SetActive(false);
                DestroySafe(old);
            }
            if (prefab == null) return;

            GameObject model = Instantiate(prefab, root, false);
            model.name = ModelObjectName;
            // The model is only for looks: its colliders would block the hover probes and the menu pointer
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) DestroySafe(c);
            foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true)) DestroySafe(rb);
            if (paint.HasValue) ApplyPaint(model, paint.Value);
        }

        /// <summary>
        /// Sets the paint colour on every renderer of <paramref name="model"/> whose material has a paint colour (all LODs).
        /// A MaterialPropertyBlock changes only this object, so bikes sharing one material can still have different colours.
        /// </summary>
        public static void ApplyPaint(GameObject model, Color paint)
        {
            var block = new MaterialPropertyBlock();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                bool paintable = false;
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.HasProperty(PaintColorId)) paintable = true;
                if (!paintable) continue;
                r.GetPropertyBlock(block);
                block.SetColor(PaintColorId, paint);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>True for objects in a loaded scene, false for prefab assets in the Project window.</summary>
        static bool IsSceneObject(GameObject go) => go.scene.IsValid();

        static void DestroySafe(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
