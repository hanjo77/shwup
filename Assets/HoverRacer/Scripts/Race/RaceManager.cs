using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer
{
    /// <summary>
    /// Simple race loop: start, lap counting, lap times, respawn after a crash.
    /// Progress is measured via the closest point on the spline - no checkpoint triggers needed.
    /// A lap only counts once the halfway point was passed (no cheating backwards over the finish line).
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public TrackGenerator track;
        public HoverbikeController bike;
        public BikeInput input;

        [Tooltip("Start position on the track (0..1)")]
        [Range(0f, 1f)] public float startT = 0f;
        [Tooltip("Reset after this many seconds in the air")]
        public float respawnAirTime = 2.5f;
        [Tooltip("Maximum distance from the track centre before a reset (m)")]
        public float maxDistanceFromTrack = 40f;
        [Tooltip("Physics rate. 90 Hz matches VR and is more stable at high speed than Unity's default (50 Hz)")]
        public float physicsRate = 90f;
        [Tooltip("Scene loaded when the menu button is pressed (must be in File > Build Profiles)")]
        public string menuScene = "MainMenu";

        public int Lap { get; private set; } = 1;
        public float CurrentLapTime { get; private set; }
        public float LastLapTime { get; private set; } = -1f;
        public float BestLapTime { get; private set; } = -1f;
        public float Progress { get; private set; }

        float lastSafeT;
        bool halfwayPassed;
        float sampleTimer;

        void Awake()
        {
            Time.fixedDeltaTime = 1f / physicsRate;
        }

        void Start()
        {
            lastSafeT = startT;
            Progress = startT;
            Respawn(startT);
        }

        void Update()
        {
            if (track == null || bike == null) return;

            CurrentLapTime += Time.deltaTime;

            if (input != null && input.ConsumeResetRequest()) Respawn(lastSafeT);
            if (input != null && input.ConsumeMenuRequest() && Application.CanStreamedLevelBeLoaded(menuScene))
            {
                SceneManager.LoadScene(menuScene);
                return;
            }
            if (bike.TimeAirborne > respawnAirTime) Respawn(lastSafeT);

            // Check progress 10x per second (GetNearestT is not free)
            sampleTimer -= Time.deltaTime;
            if (sampleTimer > 0f) return;
            sampleTimer = 0.1f;

            float t = track.GetNearestT(bike.transform.position, out float distance);
            if (bike.IsGrounded) lastSafeT = t;

            if (track.IsClosed)
            {
                if (t > 0.4f && t < 0.6f) halfwayPassed = true;
                if (halfwayPassed && Progress > 0.85f && t < 0.15f) CompleteLap();
            }
            Progress = t;

            if (distance > maxDistanceFromTrack) Respawn(lastSafeT);
        }

        void CompleteLap()
        {
            LastLapTime = CurrentLapTime;
            if (BestLapTime < 0f || LastLapTime < BestLapTime) BestLapTime = LastLapTime;
            CurrentLapTime = 0f;
            Lap++;
            halfwayPassed = false;
        }

        /// <summary>Place the bike at t on the road centre, facing the driving direction.</summary>
        public void Respawn(float t)
        {
            if (track == null || bike == null) return;
            TrackFrame f = track.GetWorldFrame(t);
            float height = bike.Profile != null ? bike.Profile.hoverHeight : 1f;
            bike.Teleport(f.position + f.up * height, Quaternion.LookRotation(f.forward, f.up));
        }
    }
}
