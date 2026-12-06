using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Phone menu: splits the screen into a "stage" and the menu panel, every frame (the phone may turn).
    /// Portrait: stage on top, panel at the bottom. Landscape: stage on the left, panel on the right.
    /// The camera moves (never the panel, it would sink into the floor). The stage shows the bike (title and options) or the spinning track model (track selection); a bike
    /// change on the track page shows the new bike for a moment. Everything is moved at runtime only -
    /// the Quest menu scene stays as it is (VR keeps bike right, track left). Added by <see cref="MainMenu"/>.
    /// </summary>
    public class FlatMenuStage : MonoBehaviour
    {
        public MainMenu menu;
        [Tooltip("The menu canvas (for its size and original centre)")]
        public RectTransform canvas;
        public Transform bike;
        public TrackHologram trackModel;

        [Header("Layout")]
        [Tooltip("Gap between the screen edge / panel and the stage, as a share of the visible height")]
        [Range(0f, 0.4f)] public float margin = 0.2f;
        [Tooltip("Portrait: height of the panel's top edge above the screen centre, as a share of half the screen height")]
        [Range(-0.5f, 0.8f)] public float panelTop = -0.2f;
        [Tooltip("Portrait: how far behind the panel the stage stands (m); negative = in front of it, nearer to the camera")]
        public float stageDepth = -1f;
        [Tooltip("Landscape: the same as Stage Depth")]
        public float landscapeStageDepth = -2f;
        [Tooltip("Share of the free area the bike or track may fill")]
        [Range(0.3f, 1f)] public float fill = 0.87f;
        [Tooltip("Moves the bike inside the stage, as a share of the stage size (x right, y up)")]
        public Vector2 bikeOffset = new Vector2(0f, -0.12f);
        [Tooltip("Moves the track model inside the stage, as a share of the stage size (x right, y up)")]
        public Vector2 trackOffset = Vector2.zero;

        [Header("Bike / track swap")]
        [Tooltip("Seconds the new bike is shown on the track page after a bike change")]
        public float bikePeekTime = 2f;
        [Tooltip("Time the bike needs to pop in or out (s)")]
        public float popTime = 0.25f;

        /// <summary>True while the screen is upright (the menu hides the preview picture then: the track is on the stage).</summary>
        public bool Portrait { get; private set; }

        /// <summary>True while the stage shows the track (not the bike).</summary>
        public bool TrackVisible => trackShown;

        Vector3 canvasCentre, bikeStartScale, bikeStartPosition, trackStartScale, trackStartPosition;
        float startDistance = 2.2f;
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
            stage.bike = bike;
            stage.trackModel = trackModel;
            return stage;
        }

        void Start()
        {
            canvasCentre = canvas.TransformPoint(canvas.rect.center);
            if (Camera.main != null)
                startDistance = Vector3.Dot(canvasCentre - Camera.main.transform.position, Camera.main.transform.forward);
            if (startDistance < 0.5f) startDistance = 2.2f;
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
            if (cam == null || canvas == null) return;
            Transform c = cam.transform;

            // The panel stays where the scene put it (moving it down would sink it into the floor);
            // the camera moves instead, so the panel lands at the bottom (portrait) or on the right (landscape)
            float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * cam.aspect;
            if (tanV <= 0f || tanH <= 0f) return;
            Vector2 panelSize = Vector2.Scale(canvas.rect.size, (Vector2)canvas.lossyScale) + Vector2.one * 0.03f; // + neon frame
            Portrait = cam.aspect < 1f;

            float distance;
            Vector2 panelCentre; // in camera space (x right, y up) at that distance
            if (Portrait)
            {
                // As wide as the screen allows, and never taller than "panelTop" down to the bottom margin
                distance = Mathf.Max(panelSize.x / (2f * tanH * (1f - margin)),
                                     panelSize.y / ((1f + panelTop - margin) * tanV));
                float h = distance * tanV;
                panelCentre = new Vector2(0f, panelTop * h - panelSize.y * 0.5f);
            }
            else
            {
                distance = Mathf.Max(startDistance, panelSize.y / (2f * tanV * (1f - margin)));
                float h = distance * tanV;
                panelCentre = new Vector2(distance * tanH - margin * h - panelSize.x * 0.5f, 0f);
            }
            c.position = canvasCentre - c.forward * distance - c.right * panelCentre.x - c.up * panelCentre.y;

            // Free stage area beside the panel
            float halfHeight = distance * tanV;
            float halfWidth = distance * tanH;
            float m = margin * halfHeight;
            Vector2 stageCentre, stageSize;
            if (Portrait)
            {
                float top = panelCentre.y + panelSize.y * 0.5f + m;
                stageCentre = new Vector2(0f, (top + halfHeight - m) * 0.5f);
                stageSize = new Vector2(halfWidth * 2f - 2f * m, halfHeight - m - top);
            }
            else
            {
                float left = panelCentre.x - panelSize.x * 0.5f - m;
                stageCentre = new Vector2((left - halfWidth + m) * 0.5f, 0f);
                stageSize = new Vector2(left + halfWidth - m, halfHeight * 2f - 2f * m);
            }

            // Too little room (very wide or very tall screen): keep the stage objects where the scene put them
            bool roomy = stageSize.x > 0.2f && stageSize.y > 0.2f;
            float stageDistance = Mathf.Max(0.3f, distance + (Portrait ? stageDepth : landscapeStageDepth));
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
            // Spin around the middle of the model, not around the stand's origin (often at the nose or the rear):
            // the model's centre, turned with the stand, lands on the stage point every frame
            Vector3 target = stagePoint + c.right * (bikeOffset.x * stageSize.x) + c.up * (bikeOffset.y * stageSize.y);
            bike.position = target - bike.rotation * (bikeCentre * fit);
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
            trackModel.transform.position = stagePoint + Camera.main.transform.right * (trackOffset.x * stageSize.x)
                                            + Camera.main.transform.up * (trackOffset.y * stageSize.y);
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
