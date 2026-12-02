using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Menu "HoverRacer/Pad Tool": places rows of pickup pads on a track.
    /// Workflow: select the track, move the orange preview with the slider (or jump to the Scene view camera),
    /// choose the extra of each pad (or "Random"), press "Add row". Random pads get a fixed random extra right away,
    /// which you can change later. Rows are stored as position along the spline, so they follow later track edits.
    /// Ctrl+Z undoes every change.
    /// </summary>
    public class PadTool : EditorWindow
    {
        TrackGenerator track;
        readonly PadRow draft = new PadRow { t = 0.25f, count = 3 };
        int evenRows = 4;
        readonly int[] draftChoice = new int[4]; // 0 = random, otherwise index + 1 into ItemDefinition.ImplementedTypes
        Vector2 scroll;

        static readonly Color PreviewColor = new Color(1f, 0.45f, 0.05f);
        const string ItemsDir = StarterSceneBuilder.GenDir + "/Items";

        [MenuItem("HoverRacer/Pad Tool", priority = 41)]
        public static void Open()
        {
            var w = GetWindow<PadTool>("Pad Tool");
            w.minSize = new Vector2(320f, 420f);
        }

        void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            Selection.selectionChanged += PickFromSelection;
            PickFromSelection();
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            Selection.selectionChanged -= PickFromSelection;
        }

        void PickFromSelection()
        {
            if (Selection.activeGameObject == null) return;
            var t = Selection.activeGameObject.GetComponentInParent<TrackGenerator>();
            if (t != null && t != track) { track = t; Repaint(); }
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox(
                "Select the track, move the orange preview in the Scene view and press 'Add row'. " +
                "Pink outlines are the rows already placed. Ctrl+Z undoes it.", MessageType.Info);

            track = (TrackGenerator)EditorGUILayout.ObjectField("Track", track, typeof(TrackGenerator), true);
            if (track == null || track.Spline == null || track.Spline.Count < 2)
            {
                EditorGUILayout.HelpBox("No TrackGenerator with at least 2 knots selected.", MessageType.Warning);
                EditorGUILayout.EndScrollView();
                return;
            }

            var pads = track.GetComponent<PickupPadTrack>();
            if (pads == null)
            {
                if (GUILayout.Button("Add pickup pads to this track", GUILayout.Height(32f)))
                {
                    pads = Undo.AddComponent<PickupPadTrack>(track.gameObject);
                    AssignMaterials(pads);
                }
                EditorGUILayout.EndScrollView();
                return;
            }
            if (pads.padMaterial == null || pads.shieldMaterial == null)
            {
                EditorGUILayout.HelpBox("Pad or shield material missing (needed in Quest builds).", MessageType.Warning);
                if (GUILayout.Button("Create pad and shield materials")) AssignMaterials(pads);
            }

            // ---------- New row ----------
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("New row (orange)", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            draft.t = EditorGUILayout.Slider(new GUIContent("Position (0..1)", "Along the track, like the race start"), draft.t, 0f, 1f);
            draft.count = EditorGUILayout.IntSlider(new GUIContent("Pads", "Side by side"), draft.count, 1, 4);
            float half = track.GetWorldFrame(draft.t).width * 0.5f;
            draft.lateral = EditorGUILayout.Slider(new GUIContent("Sideways (m)", "+ = right"), draft.lateral, -half, half);
            string[] draftOptions = DraftOptions();
            for (int i = 0; i < draft.count; i++)
                draftChoice[i] = EditorGUILayout.Popup($"Pad {i + 1} (left to right)", draftChoice[i], draftOptions);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Jump to Scene camera", "Position = the track point closest to the Scene view camera")))
                {
                    SceneView view = SceneView.lastActiveSceneView;
                    if (view != null) { draft.t = track.GetNearestT(view.camera.transform.position, out _); SceneView.RepaintAll(); }
                }
                if (GUILayout.Button("Frame in Scene view"))
                {
                    SceneView view = SceneView.lastActiveSceneView;
                    if (view != null) view.LookAt(track.GetWorldFrame(draft.t).position);
                }
            }
            if (GUILayout.Button("Add row", GUILayout.Height(30f)))
            {
                Undo.RecordObject(pads, "Add pad row");
                var row = new PadRow { t = draft.t, count = draft.count, lateral = draft.lateral };
                for (int i = 0; i < draft.count; i++)
                    row.items.Add(draftChoice[i] > 0 ? ItemDefinition.ImplementedTypes[draftChoice[i] - 1] : RandomType());
                pads.rows.Add(row);
                pads.rows.Sort((a, b) => a.t.CompareTo(b.t));
                Changed(pads);
            }

            // ---------- Spread evenly ----------
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Quick start", EditorStyles.boldLabel);
            evenRows = EditorGUILayout.IntSlider(new GUIContent("Rows", "Spread evenly over one lap, the first one a bit after the start"), evenRows, 1, 12);
            if (GUILayout.Button("Replace all rows with evenly spread rows"))
            {
                var race = FindFirstObjectByType<RaceManager>();
                float start = race != null ? race.startT : 0f;
                Undo.RecordObject(pads, "Spread pad rows");
                pads.rows.Clear();
                for (int i = 0; i < evenRows; i++)
                {
                    var row = new PadRow { t = Mathf.Repeat(start + (i + 0.5f) / evenRows, 1f), count = 3 };
                    FillRandom(row, true);
                    pads.rows.Add(row);
                }
                pads.rows.Sort((a, b) => a.t.CompareTo(b.t));
                Changed(pads);
            }

            // ---------- Existing rows ----------
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Rows ({pads.rows.Count})", EditorStyles.boldLabel);
            if (HasOpenPads(pads) && GUILayout.Button(new GUIContent("Give every pad without an extra a random one",
                    "Rows from before pads had fixed extras are filled at random every race until you do this")))
            {
                Undo.RecordObject(pads, "Fill pads");
                foreach (PadRow r in pads.rows) FillRandom(r, false);
                Changed(pads);
            }
            for (int i = 0; i < pads.rows.Count; i++)
            {
                PadRow row = pads.rows[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.BeginChangeCheck();
                    float t = EditorGUILayout.FloatField(row.t, GUILayout.Width(60f));
                    int count = EditorGUILayout.IntSlider(row.count, 1, 4);
                    float lateral = EditorGUILayout.FloatField(row.lateral, GUILayout.Width(50f));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(pads, "Edit pad row");
                        row.t = Mathf.Clamp01(t);
                        row.count = count;
                        row.lateral = lateral;
                        Changed(pads);
                    }
                    if (GUILayout.Button("Edit", GUILayout.Width(40f)))
                    {
                        draft.t = row.t; draft.count = row.count; draft.lateral = row.lateral;
                        SceneView view = SceneView.lastActiveSceneView;
                        if (view != null) view.LookAt(track.GetWorldFrame(row.t).position);
                    }
                    if (GUILayout.Button("X", GUILayout.Width(24f)))
                    {
                        Undo.RecordObject(pads, "Remove pad row");
                        pads.rows.RemoveAt(i);
                        Changed(pads);
                        GUIUtility.ExitGUI();
                    }
                }
                // The extras of this row's pads, left to right
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(16f);
                    string[] names = TypeNames();
                    for (int p = 0; p < Mathf.Clamp(row.count, 1, 4); p++)
                    {
                        int current = row.TryGetItem(p, out ItemType type) ? System.Array.IndexOf(ItemDefinition.ImplementedTypes, type) : -1;
                        GUI.color = current >= 0 ? ItemDefinition.DefaultColor(type) : Color.white;
                        int chosen = EditorGUILayout.Popup(current, names);
                        GUI.color = Color.white;
                        if (chosen != current && chosen >= 0)
                        {
                            Undo.RecordObject(pads, "Change pad extra");
                            SetItem(row, p, ItemDefinition.ImplementedTypes[chosen]);
                            Changed(pads);
                        }
                    }
                    if (GUILayout.Button(new GUIContent("Shuffle", "New random extras for this row"), GUILayout.Width(60f)))
                    {
                        Undo.RecordObject(pads, "Shuffle pad extras");
                        FillRandom(row, true);
                        Changed(pads);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        // ------------------------------------------------------------------ Extras per pad

        static string[] TypeNames() => System.Array.ConvertAll(ItemDefinition.ImplementedTypes, t => t.ToString());

        static string[] DraftOptions()
        {
            var options = new string[ItemDefinition.ImplementedTypes.Length + 1];
            options[0] = "Random";
            for (int i = 0; i < ItemDefinition.ImplementedTypes.Length; i++) options[i + 1] = ItemDefinition.ImplementedTypes[i].ToString();
            return options;
        }

        static ItemType RandomType() => ItemDefinition.ImplementedTypes[Random.Range(0, ItemDefinition.ImplementedTypes.Length)];

        static void SetItem(PadRow row, int index, ItemType type)
        {
            while (row.items.Count <= index) row.items.Add(RandomType());
            row.items[index] = type;
        }

        /// <summary>Random extras for the row's pads: all of them, or only the ones without a (working) extra.</summary>
        static void FillRandom(PadRow row, bool all)
        {
            for (int i = 0; i < Mathf.Clamp(row.count, 1, 4); i++)
                if (all || !row.TryGetItem(i, out _)) SetItem(row, i, RandomType());
        }

        static bool HasOpenPads(PickupPadTrack pads)
        {
            foreach (PadRow r in pads.rows)
                for (int i = 0; i < Mathf.Clamp(r.count, 1, 4); i++)
                    if (!r.TryGetItem(i, out _)) return true;
            return false;
        }

        static void Changed(PickupPadTrack pads)
        {
            EditorUtility.SetDirty(pads);
            EditorSceneManager.MarkSceneDirty(pads.gameObject.scene);
            SceneView.RepaintAll();
        }

        void OnSceneGUI(SceneView view)
        {
            if (track == null || track.Spline == null) return;
            var pads = track.GetComponent<PickupPadTrack>();
            Vector2 size = pads != null ? pads.padSize : new Vector2(2.4f, 2.4f);
            float spacing = size.x + (pads != null ? pads.padGap : 1.2f);
            Handles.color = PreviewColor;
            for (int i = 0; i < draft.count; i++)
            {
                Pose pose = PickupPadTrack.PadPose(track, draft, i, spacing);
                Color c = draftChoice[i] > 0 ? ItemDefinition.DefaultColor(ItemDefinition.ImplementedTypes[draftChoice[i] - 1]) : PreviewColor;
                using (new Handles.DrawingScope(c, Matrix4x4.TRS(pose.position + pose.up * 0.15f, pose.rotation, Vector3.one)))
                {
                    Handles.DrawWireCube(Vector3.zero, new Vector3(size.x, 0.1f, size.y));
                    Handles.DrawWireCube(Vector3.up * 1.9f, Vector3.one * 0.5f);
                }
            }
        }

        // ------------------------------------------------------------------ Materials

        /// <summary>Creates (or reuses) the pad and shield materials in Generated/Items and puts them on the track.</summary>
        static void AssignMaterials(PickupPadTrack pads)
        {
            if (!AssetDatabase.IsValidFolder(StarterSceneBuilder.GenDir))
                AssetDatabase.CreateFolder(StarterSceneBuilder.Root, "Generated");
            if (!AssetDatabase.IsValidFolder(ItemsDir))
                AssetDatabase.CreateFolder(StarterSceneBuilder.GenDir, "Items");

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Undo.RecordObject(pads, "Assign pad materials");
            if (pads.padMaterial == null) pads.padMaterial = GetOrCreate("PickupPad", unlit, Color.white, false);
            if (pads.shieldMaterial == null) pads.shieldMaterial = GetOrCreate("ShieldBubble", unlit, new Color(0.1f, 0.45f, 0.8f, 1f), true);
            AssetDatabase.SaveAssets();
            Changed(pads);
        }

        static Material GetOrCreate(string name, Shader shader, Color color, bool additive)
        {
            string path = $"{ItemsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(shader) { name = name };
            mat.SetColor("_BaseColor", color);
            if (additive)
            {
                // URP transparent, additive blending: the bubble only brightens what is behind it (glow, no dark edges)
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 2f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
