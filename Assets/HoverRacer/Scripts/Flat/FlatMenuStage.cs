using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Phone menu: splits the screen into a "stage" and the menu panel, every frame (the phone may turn).
    /// Portrait: stage on top, panel at the bottom. Landscape: stage on the left, panel on the right.
    /// The stage shows the bike (title and options) or the spinning track model (track selection); a bike
    /// change on the track page shows the new bike for a moment. Everything is moved at runtime only -
    /// the Quest menu scene stays as it is (VR keeps bike right, track left). Added by <see cref="MainMenu"/>.
    /// </summary>
    public class FlatMenuStage : MonoBehaviour
    {
        public MainMenu menu;
        [Tooltip("Everything of the menu panel (canvas + neon frame), moved as a whole")]
        public Transform panelRoot;
        [Tooltip("The menu canvas (for its size and original centre)")]
        public RectTransform canvas;
        public Transform bike;
        public TrackHologram trackModel;

        [Header("Layout")]
        [Tooltip("Gap between the screen edge / panel and the stage, as a share of the visible height")]
        [Range(0f, 0.2f)] public float margin = 0.04f;
        [Tooltip("How far behind the panel the stage stands (m), so nothing cuts through the panel")]
        public float stageDepth = 0.6f;
        [Tooltip("Share of the free area the bike or track may fill")]
        [Range(0.3f, 1f)] public float fill = 0.85f;

        [Header("Bike / track swap")]
        [Tooltip("Seconds the new bike is shown on the track page after a bike change")]
        public float bikePeekTime = 2f;
        [Tooltip("Time the bike needs to pop in or out (s)")]
        public float popTime = 0.25f;

        /// <summary>True while the screen is upright (the menu hides the preview picture then: the track is on the stage).</summary>
        public bool Portrait { get; private set; }

        /// <summary>True while the stage shows the track (not the bike).</summary>
        public bool TrackVisible => trackShown;

        Vector3 rootStart, canvasCentreStart, bikeStartScale, bikeStartPosition, trackStartScale, trackStartPosition;
        Quaternion rootStartRotation;
        bool trackPage, trackShown;
        float peekUntil = -1f;
        float bikePop = 1f;
        Vector3 bikeSize = Vector3.one, bikeCentre;
        float boundsTimer;

        public static FlatMenuStage Create(MainMenu menu, RectTransform canvas, Transform bike, TrackHologram trackModel)
        {
            if (canvas == null) return null;
            var stage = menu.gameObject.AddComponent<FlatMenuStage>();
            stage.menu = menu;
            stage.canvas = canvas;
            stage.panelRoot = canvas.parent != null ? canvas.parent : canvas;
            stage.bike = bike;
            stage.trackModel = trackModel;
            return stage;
        }

        void Start()
        {
            rootStart = panelRoot.position;
            rootStartRotation = panelRoot.rotation;
            canvasCentreStart = canvas.TransformPoint(canvas.rect.center);
            if (bike != null)
            {
                bikeStartScale = bike.localScale;
                bikeStartPosition = bike.position;
            }
            if (trackModel != null)
            {
                trackStartScale = trackModel.transform.localScale;
                trackStartPosition = trackModel.transform.position;
            }
        }

        /// <summary>The menu switched pages: the track page shows the track, every other page the bike.</summary>
        public void SetTrackPage(bool on)
        {
            trackPage = on;
            peekUntil = -1f;
        }

        /// <summary>The bike was changed on the track page: show it for <see cref="bikePeekTime"/> seconds.</summary>
        public void PeekBike()
        {
            if (trackPage) peekUntil = Time.unscaledTime + bikePeekTime;
            boundsTimer = 0f; // new model: measure again
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null || panelRoot == null) return;
            Transform c = cam.transform;

            // How much of the world the camera sees at the panel's distance
            float distance = Vector3.Dot(canvasCentreStart - c.position, c.forward);
            if (distance <= 0.1f) return;
            float halfHeight = distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * cam.aspect;
            Vector2 panelSize = Vector2.Scale(canvas.rect.size, (Vector2)canvas.lossyScale) + Vector2.one * 0.06f; // + neon frame
            float m = margin * halfHeight;
            Portrait = cam.aspect < 1f;

            // Panel centre and free stage area in camera space (x right, y up)
            Vector2 panelCentre, stageCentre, stageSize;
            if (Portrait)
            {
                panelCentre = new Vector2(0f, -halfHeight + m + panelSize.y * 0.5f);
                float top = panelCentre.y + panelSize.y * 0.5f + m;
                stageCentre = new Vector2(0f, (top + halfHeight - m) * 0.5f);
                stageSize = new Vector2(halfWidth * 2f - 2f * m, halfHeight - m - top);
            }
            else
            {
                panelCentre = new Vector2(halfWidth - m - panelSize.x * 0.5f, 0f);
                float left = panelCentre.x - panelSize.x * 0.5f - m;
                stageCentre = new Vector2((left - halfWidth + m) * 0.5f, 0f);
                stageSize = new Vector2(left + halfWidth - m, halfHeight * 2f - 2f * m);
            }

            // Move the whole panel (canvas + frame) so its centre lands on panelCentre
            Vector3 panelTarget = c.position + c.right * panelCentre.x + c.up * panelCentre.y + c.forward * distance;
            panelRoot.SetPositionAndRotation(rootStart + (panelTarget - canvasCentreStart), rootStartRotation);

            // Too little room (very wide or very tall screen): keep the stage objects where the scene put them
            bool roomy = stageSize.x > 0.2f && stageSize.y > 0.2f;
            float stageDistance = distance + stageDepth;
            stageSize *= stageDistance / distance * fill;
            Vector3 stagePoint = c.position + (c.right * stageCentre.x + c.up * stageCentre.y) * (stageDistance / distance) + c.forward * stageDistance;

            UpdateBike(stagePoint, stageSize, c, roomy);
            UpdateTrack(stagePoint, stageSize, roomy);
        }

        void UpdateBike(Vector3 stagePoint, Vector2 stageSize, Transform c, bool roomy)
        {
            if (bike == null) return;
            bool show = !trackPage || Time.unscaledTime < peekUntil;
            bikePop = Mathf.MoveTowards(bikePop, show ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, popTime));
            if (bike.gameObject.activeSelf != bikePop > 0.001f) bike.gameObject.SetActive(bikePop > 0.001f);
            if (bikePop <= 0.001f) return;

            if (!roomy)
            {
                bike.localScale = bikeStartScale * bikePop;
                bike.position = bikeStartPosition;
                return;
            }
            boundsTimer -= Time.unscaledDeltaTime;
            if (boundsTimer <= 0f)
            {
                boundsTimer = 0.5f; // the menu may swap the model (bike choice)
                MeasureBike();
            }
            // Turning bike: its widest view is the diagonal of its footprint
            float across = Mathf.Max(0.01f, new Vector2(bikeSize.x, bikeSize.z).magnitude);
            float fit = Mathf.Min(stageSize.x / across, stageSize.y / Mathf.Max(0.01f, bikeSize.y));
            float ease = Mathf.SmoothStep(0f, 1f, bikePop);
            bike.localScale = bikeStartScale * (fit * ease);
            bike.position = stagePoint - c.up * (bikeCentre.y * fit);
        }

        void UpdateTrack(Vector3 stagePoint, Vector2 stageSize, bool roomy)
        {
            if (trackModel == null) return;
            bool show = trackPage && Time.unscaledTime >= peekUntil;
            if (show != trackShown)
            {
                trackShown = show;
                if (show) menu.ShowTrackModel();
                else trackModel.Hide();
            }
            if (!roomy)
            {
                trackModel.transform.position = trackStartPosition;
                trackModel.transform.localScale = trackStartScale;
                return;
            }
            // The tilted model is about as wide as its size and a bit more than half as high
            float size = Mathf.Max(0.1f, trackModel.size);
            float fit = Mathf.Min(stageSize.x / size, stageSize.y / (size * 0.75f));
            trackModel.transform.position = stagePoint;
            trackModel.transform.localScale = Vector3.one * fit;
        }

        /// <summary>Size of the bike model in its own (unscaled, unturned) space, from the mesh bounds of all its parts.</summary>
        void MeasureBike()
        {
            bool any = false;
            var b = new Bounds();
            foreach (MeshFilter mf in bike.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null) Add(ref b, ref any, mf.transform, mf.sharedMesh.bounds);
            foreach (SkinnedMeshRenderer smr in bike.GetComponentsInChildren<SkinnedMeshRenderer>())
                Add(ref b, ref any, smr.transform, smr.localBounds);
            if (!any) return;
            // Local bounds times the scene scale = size at fit 1 (the stand has no scaled parent)
            bikeSize = Vector3.Scale(b.size, bikeStartScale);
            bikeCentre = Vector3.Scale(b.center, bikeStartScale);
        }

        void Add(ref Bounds b, ref bool any, Transform t, Bounds local)
        {
            // The 8 corners in the bike's own space, so the spin of the turntable does not change the result
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 p = bike.InverseTransformPoint(t.TransformPoint(corner));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
    }
}
