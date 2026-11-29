using System.Collections.Generic;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace HoverRacer.EditorTools
{
    /// <summary>
    /// Menu "HoverRacer/Looping-Werkzeug": inserts a loop into the spline of a TrackGenerator.
    /// Workflow: select the track, pick the entry knot, tune radius/offset while watching the
    /// preview in the Scene view, then press "Looping einfügen". Ctrl+Z undoes it.
    /// The tool only adds normal spline knots + sections, so the loop can be edited by hand afterwards.
    /// </summary>
    public class LoopTool : EditorWindow
    {
        TrackGenerator track;
        int entryKnot;
        LoopSettings settings = new LoopSettings();
        bool overrideWidth;
        float loopWidth = 14f;
        float loopArc;
        float wallHeight = 1.2f;
        bool showPreview = true;
        bool showKnotNumbers = true;
        HoverbikeProfile profile;
        Vector2 scroll;

        static readonly Color PreviewColor = new Color(1f, 0.45f, 0.05f);
        static readonly Color NormalColor = new Color(0.2f, 1f, 0.4f);

        [MenuItem("HoverRacer/Looping-Werkzeug", priority = 40)]
        public static void Open()
        {
            var w = GetWindow<LoopTool>("Looping");
            w.minSize = new Vector2(320f, 420f);
        }

        void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            Selection.selectionChanged += PickFromSelection;
            PickFromSelection();
            if (profile == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:HoverbikeProfile");
                if (guids.Length > 0)
                    profile = AssetDatabase.LoadAssetAtPath<HoverbikeProfile>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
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
            if (t != null && t != track)
            {
                track = t;
                entryKnot = 0;
                LoadSectionDefaults();
                Repaint();
            }
        }

        void LoadSectionDefaults()
        {
            if (track == null) return;
            track.SyncSections();
            if (entryKnot < track.sections.Count)
            {
                TrackSection s = track.sections[entryKnot];
                if (!overrideWidth) loopWidth = s.width;
                loopArc = s.arc;
                wallHeight = s.wallHeight;
            }
        }

        // ------------------------------------------------------------------ Window

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox(
                "Strecke auswählen, Einfahrtsknoten wählen, Werte einstellen und die orange Vorschau in der Szene prüfen. " +
                "Danach 'Looping einfügen'. Strg+Z macht es rückgängig.", MessageType.Info);

            EditorGUI.BeginChangeCheck();
            track = (TrackGenerator)EditorGUILayout.ObjectField("Strecke", track, typeof(TrackGenerator), true);
            if (EditorGUI.EndChangeCheck()) { entryKnot = 0; LoadSectionDefaults(); }

            if (track == null || track.Spline == null || track.Spline.Count < 2)
            {
                EditorGUILayout.HelpBox("Kein TrackGenerator mit mindestens 2 Knoten ausgewählt.", MessageType.Warning);
                EditorGUILayout.EndScrollView();
                return;
            }
            Spline spline = track.Spline;

            EditorGUI.BeginChangeCheck();
            entryKnot = EditorGUILayout.IntSlider(new GUIContent("Einfahrtsknoten", "Der Looping beginnt an diesem Knoten (Nummern siehe Szene)"),
                entryKnot, 0, spline.Count - 1);
            if (EditorGUI.EndChangeCheck()) { LoadSectionDefaults(); SceneView.RepaintAll(); }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Form", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            settings.radius = EditorGUILayout.Slider(new GUIContent("Radius (m)", "Höchster Punkt = 2 x Radius"), settings.radius, 5f, 150f);
            settings.lateralOffset = EditorGUILayout.Slider(new GUIContent("Seitlicher Versatz (m)",
                "Wie weit die Ausfahrt neben der Einfahrt liegt. Muss grösser als die Streckenbreite sein"), settings.lateralOffset, 0f, 100f);
            settings.offsetToRight = EditorGUILayout.Toggle(new GUIContent("Versatz nach rechts", "Aus = nach links"), settings.offsetToRight);
            settings.turns = EditorGUILayout.IntSlider(new GUIContent("Umläufe", "2 = Doppel-Looping"), settings.turns, 1, 3);
            settings.knotsPerTurn = EditorGUILayout.IntSlider(new GUIContent("Knoten pro Umlauf", "Mehr = runder"), settings.knotsPerTurn, 6, 24);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Fahrbahn im Looping", EditorStyles.boldLabel);
            overrideWidth = EditorGUILayout.Toggle(new GUIContent("Eigene Breite", "Aus = Breite des Einfahrtsknotens"), overrideWidth);
            using (new EditorGUI.DisabledScope(!overrideWidth))
                loopWidth = EditorGUILayout.Slider("Breite (m)", loopWidth, 2f, 60f);
            loopArc = EditorGUILayout.Slider(new GUIContent("Wölbung (°)", "0 = flach, 180 = Halfpipe"), loopArc, 0f, 360f);
            wallHeight = EditorGUILayout.Slider("Bandenhöhe (m)", wallHeight, 0f, 5f);

            EditorGUILayout.Space();
            showPreview = EditorGUILayout.Toggle("Vorschau zeigen", showPreview);
            showKnotNumbers = EditorGUILayout.Toggle("Knotennummern zeigen", showKnotNumbers);
            profile = (HoverbikeProfile)EditorGUILayout.ObjectField(new GUIContent("Bike-Profil", "Für die g-Kraft-Anzeige"), profile, typeof(HoverbikeProfile), false);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();

            if (!overrideWidth && entryKnot < track.sections.Count) loopWidth = track.sections[entryKnot].width;

            DrawInfoAndWarnings(spline);

            EditorGUILayout.Space();
            if (GUILayout.Button("Looping einfügen", GUILayout.Height(32f)))
                InsertLoop();

            EditorGUILayout.EndScrollView();
        }

        void DrawInfoAndWarnings(Spline spline)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Info", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Höhe", $"{settings.radius * 2f:0} m");
            EditorGUILayout.LabelField("Länge", $"{LoopShape.ApproxLength(settings):0} m");
            EditorGUILayout.LabelField("Neue Knoten", $"{settings.knotsPerTurn * settings.turns}");
            if (profile != null)
            {
                float g = LoopShape.GForce(profile.maxSpeed, settings.radius);
                EditorGUILayout.LabelField("Fliehkraft bei Vollgas", $"{g:0.0} g ({profile.maxSpeed * 3.6f:0} km/h)");
            }

            float clearance = settings.lateralOffset - loopWidth;
            if (clearance < 1f)
                EditorGUILayout.HelpBox($"Der Versatz ist kleiner als die Breite + 1 m. Die Ausfahrt trifft die Einfahrt. " +
                                        $"Mindestens {loopWidth + 1f:0} m einstellen.", MessageType.Error);

            if (settings.radius < loopWidth * 0.75f)
                EditorGUILayout.HelpBox("Sehr enger Radius im Verhältnis zur Breite: die Fahrbahn wird im Looping stark verzerrt.", MessageType.Warning);

            // Is the next knot far enough away for the track to curve back after the exit?
            int next = entryKnot + 1;
            if (spline.Closed) next %= spline.Count;
            if (next < spline.Count && next != entryKnot)
            {
                GetEntryFrame(spline, out Vector3 p, out Vector3 f, out Vector3 u);
                LoopShape.BuildEntryBasis(f, u, out Vector3 F, out Vector3 U, out Vector3 R);
                Vector3 exit = p + R * (settings.lateralOffset * (settings.offsetToRight ? 1f : -1f) * settings.turns);
                float d = Vector3.Distance(exit, (Vector3)spline[next].Position);
                if (d < settings.radius)
                    EditorGUILayout.HelpBox($"Der nächste Knoten ({next}) ist nur {d:0} m von der Ausfahrt entfernt. " +
                                            "Die Strecke danach wird sehr eng. Knoten weiter weg schieben oder anderen Einfahrtsknoten wählen.",
                        MessageType.Warning);
            }
        }

        // ------------------------------------------------------------------ Geometry helpers

        /// <summary>Entry position, direction and (unbanked) up of the chosen knot, in spline space.</summary>
        void GetEntryFrame(Spline spline, out Vector3 position, out Vector3 forward, out Vector3 up)
        {
            float t = spline.ConvertIndexUnit(entryKnot, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            position = (Vector3)spline[entryKnot].Position;
            forward = ((Vector3)spline.EvaluateTangent(t)).normalized;
            up = (Vector3)spline.EvaluateUpVector(t);
        }

        // ------------------------------------------------------------------ Apply

        void InsertLoop()
        {
            Spline spline = track.Spline;
            SplineContainer container = track.Container;
            GetEntryFrame(spline, out Vector3 p, out Vector3 f, out Vector3 u);

            List<BezierKnot> knots = LoopShape.BuildKnots(settings, p, f, u);
            BezierKnot entry = LoopShape.BuildEntryKnot(settings, spline[entryKnot], f, u);

            Undo.RecordObjects(new Object[] { container, track }, "Looping einfügen");

            // Sections first, so there is always one section per knot
            track.SyncSections();
            for (int i = 0; i < knots.Count; i++)
            {
                track.sections.Insert(entryKnot + 1, new TrackSection
                {
                    width = loopWidth,
                    bank = 0f, // banking inside a loop would twist the track sideways
                    arc = loopArc,
                    wallHeight = wallHeight,
                });
            }

            // Entry knot: make it non-auto, so it keeps pointing straight into the loop
            spline.SetTangentMode(entryKnot, TangentMode.Continuous);
            spline.SetKnot(entryKnot, entry);

            for (int i = 0; i < knots.Count; i++)
                spline.Insert(entryKnot + 1 + i, knots[i], TangentMode.Mirrored);

            EditorUtility.SetDirty(container);
            EditorUtility.SetDirty(track);
            EditorSceneManager.MarkSceneDirty(track.gameObject.scene);
            track.Rebuild();
            SceneView.RepaintAll();

            Debug.Log($"[HoverRacer] Looping eingefügt nach Knoten {entryKnot}: {knots.Count} neue Knoten " +
                      $"({entryKnot + 1}..{entryKnot + knots.Count}).", track);
        }

        // ------------------------------------------------------------------ Scene preview

        void OnSceneGUI(SceneView view)
        {
            if (track == null || track.Spline == null || track.Spline.Count < 2) return;
            Spline spline = track.Spline;
            Transform tr = track.transform;
            entryKnot = Mathf.Clamp(entryKnot, 0, spline.Count - 1);

            if (showKnotNumbers)
            {
                for (int i = 0; i < spline.Count; i++)
                {
                    Vector3 kp = tr.TransformPoint((Vector3)spline[i].Position);
                    Handles.Label(kp + Vector3.up * 3f, i == entryKnot ? $"[{i}] Einfahrt" : i.ToString(), EditorStyles.whiteBoldLabel);
                }
            }
            if (!showPreview) return;

            GetEntryFrame(spline, out Vector3 p, out Vector3 f, out Vector3 u);
            LoopShape.BuildEntryBasis(f, u, out Vector3 F, out Vector3 U, out Vector3 R);

            const int samples = 128;
            float total = LoopShape.TotalAngle(settings);
            int count = samples * settings.turns;
            var center = new Vector3[count + 1];
            var left = new Vector3[count + 1];
            var right = new Vector3[count + 1];
            float half = loopWidth * 0.5f;

            for (int i = 0; i <= count; i++)
            {
                float theta = total * i / count;
                LoopShape.Evaluate(settings, theta, out Vector3 lp, out Vector3 lf, out Vector3 lu);
                Vector3 pos = p + R * lp.x + U * lp.y + F * lp.z;
                Vector3 fwd = R * lf.x + U * lf.y + F * lf.z;
                Vector3 up = R * lu.x + U * lu.y + F * lu.z;
                Vector3 side = Vector3.Cross(up, fwd).normalized;
                center[i] = tr.TransformPoint(pos);
                left[i] = tr.TransformPoint(pos - side * half);
                right[i] = tr.TransformPoint(pos + side * half);
            }

            Handles.color = PreviewColor;
            Handles.DrawAAPolyLine(4f, center);
            Handles.DrawAAPolyLine(2f, left);
            Handles.DrawAAPolyLine(2f, right);

            // Surface normals: this is where the track gravity will pull the bike
            int knotCount = settings.knotsPerTurn * settings.turns;
            Handles.color = NormalColor;
            for (int i = 0; i <= knotCount; i++)
            {
                float theta = total * i / knotCount;
                LoopShape.Evaluate(settings, theta, out Vector3 lp, out _, out Vector3 lu);
                Vector3 pos = tr.TransformPoint(p + R * lp.x + U * lp.y + F * lp.z);
                Vector3 up = tr.TransformDirection(R * lu.x + U * lu.y + F * lu.z);
                Handles.DrawLine(pos, pos + up * Mathf.Min(6f, settings.radius * 0.3f));
            }
        }
    }
}
