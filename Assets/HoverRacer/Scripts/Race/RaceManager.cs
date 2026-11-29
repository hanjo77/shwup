using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Einfacher Renn-Loop: Start, Runden zählen, Rundenzeiten, Respawn nach Absturz.
    /// Fortschritt wird über die nächstgelegene Stelle auf der Spline bestimmt - keine Checkpoint-Trigger nötig.
    /// Eine Runde zählt nur, wenn die Streckenhälfte passiert wurde (kein Abkürzen rückwärts über die Ziellinie).
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public TrackGenerator track;
        public HoverbikeController bike;
        public BikeInput input;

        [Tooltip("Startposition auf der Strecke (0..1)")]
        [Range(0f, 1f)] public float startT = 0f;
        [Tooltip("Nach so vielen Sekunden in der Luft wird zurückgesetzt")]
        public float respawnAirTime = 2.5f;
        [Tooltip("Maximaler Abstand zur Streckenmitte, bevor zurückgesetzt wird (m)")]
        public float maxDistanceFromTrack = 40f;
        [Tooltip("Physik-Takt. 90 Hz passt zu VR und ist bei hohem Tempo stabiler als Unitys Standard (50 Hz)")]
        public float physicsRate = 90f;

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
            if (bike.TimeAirborne > respawnAirTime) Respawn(lastSafeT);

            // Fortschritt 10x pro Sekunde prüfen (GetNearestT ist nicht ganz gratis)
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

        /// <summary>Bike an Stelle t in Fahrtrichtung auf die Fahrbahnmitte setzen.</summary>
        public void Respawn(float t)
        {
            if (track == null || bike == null) return;
            TrackFrame f = track.GetWorldFrame(t);
            float height = bike.Profile != null ? bike.Profile.hoverHeight : 1f;
            bike.Teleport(f.position + f.up * height, Quaternion.LookRotation(f.forward, f.up));
        }
    }
}
