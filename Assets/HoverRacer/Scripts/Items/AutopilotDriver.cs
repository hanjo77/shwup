using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// The Autopilot extra: for a few seconds the computer drives the player's bike with the same maths as the
    /// AI opponents (<see cref="AIDriverMath"/>): follow the track, hold a lane, brake before turns.
    /// The player's own input keeps running underneath; at the end control is handed back smoothly
    /// (blended over <see cref="handoverTime"/>), so the bike doesn't jerk. Throttle comes from the autopilot,
    /// so on the exercise bike you get a short break from pedalling.
    /// Swapped in as <see cref="HoverbikeController.input"/> by <see cref="ItemHolder"/>.
    /// </summary>
    public class AutopilotDriver : BikeControls
    {
        [Tooltip("Target speed on straights as a share of the bike's top speed (1 = flat out)")]
        [Range(0.5f, 1f)] public float speedFactor = 1f;
        [Tooltip("Tuck on straights for the extra top speed (like leaning forward yourself)")]
        public bool tuck = true;
        [Tooltip("Safety margin in turns (lower = brakes earlier, 1 = as late as the maths allows)")]
        [Range(0.3f, 1f)] public float cornerMargin = 0.9f;
        [Tooltip("Assumed braking (m/s²) when planning for turns")]
        public float brakingDecel = 25f;
        [Tooltip("Steering strength")]
        [Range(0.5f, 3f)] public float steerGain = 1.3f;
        public float steerSmoothing = 8f;
        [Tooltip("Lane change speed towards the racing line (m/s)")]
        public float laneChangeSpeed = 2.5f;
        [Tooltip("Seconds over which control goes back to the player at the end")]
        public float handoverTime = 0.6f;

        /// <summary>True while it drives until the bike stops (the winner's honour lap), not as a timed extra.</summary>
        public bool UntilStopped { get; private set; }

        /// <summary>True while the autopilot drives (including the handover).</summary>
        public bool Engaged => timeLeft > 0f;
        public float TimeLeft => timeLeft;

        HoverbikeController bike;
        TrackGenerator track;
        BikeControls player;
        float timeLeft;
        float trackT;
        float lane;
        float aiSteer;
        float cornerLimit = float.MaxValue;
        float cornerTimer;
        float driveTuck;

        const int CornerSamples = 6;

        void Awake()
        {
            bike = GetComponent<HoverbikeController>();
        }

        /// <summary>Takes over the bike for <paramref name="seconds"/>. Returns false when there is no track to follow.</summary>
        public bool Engage(float seconds)
        {
            if (bike == null) bike = GetComponent<HoverbikeController>();
            if (track == null)
            {
                RaceManager race = FindFirstObjectByType<RaceManager>();
                track = race != null ? race.track : FindFirstObjectByType<TrackGenerator>();
            }
            if (track == null || bike == null) return false;

            if (!Engaged)
            {
                player = bike.input;
                trackT = track.GetNearestT(bike.transform.position, out _);
                TrackFrame f = track.GetWorldFrame(trackT);
                lane = Vector3.Dot(bike.transform.position - f.position, f.right); // start in the current lane
                aiSteer = player != null ? player.Steer : 0f;
                cornerTimer = 0f;
                bike.input = this;
            }
            timeLeft = Mathf.Max(timeLeft, seconds); // a second autopilot extends the first
            return true;
        }

        /// <summary>
        /// Drives the bike from now on without a time limit (the winner's honour lap). The race state of the player's
        /// controls (speed limit, stop at the line) is still copied every step, so the bike follows the race rules.
        /// </summary>
        public bool EngageUntilStopped()
        {
            if (!Engage(float.MaxValue)) return false;
            UntilStopped = true;
            return true;
        }

        void FixedUpdate()
        {
            if (!Engaged) return;
            float dt = Time.fixedDeltaTime;
            timeLeft -= dt;

            Drive(dt);

            // Handover: blend from the autopilot to the player's own controls during the last moments
            float toPlayer = player != null ? 1f - Mathf.Clamp01(timeLeft / Mathf.Max(0.01f, handoverTime)) : 0f;
            if (player != null)
            {
                Steer = Mathf.Lerp(aiSteer, player.Steer, toPlayer);
                Throttle = Mathf.Lerp(Throttle, player.Throttle, toPlayer);
                Brake = Mathf.Lerp(Brake, player.Brake, toPlayer);
                Tuck = Mathf.Lerp(driveTuck, player.Tuck, toPlayer);
                CopyRaceState(player); // the finish still makes the bike roll out and stop
            }
            else { Steer = aiSteer; Tuck = driveTuck; }

            if (timeLeft <= 0f) Disengage();
        }

        void Drive(float dt)
        {
            HoverbikeProfile p = bike.Profile;
            if (p == null) return;
            float length = Mathf.Max(1f, track.Length);
            Vector3 pos = bike.transform.position;
            float speed = bike.Speed;

            TrackFrame here = Follow(pos, length);
            float halfRoom = Mathf.Max(0f, here.width * 0.5f - 2f);
            lane = Mathf.MoveTowards(Mathf.Clamp(lane, -halfRoom, halfRoom), 0f, laneChangeSpeed * dt);

            // Steering: aim at a point ahead on the lane (pure pursuit, like the AI)
            float lookAhead = Mathf.Max(10f, speed * 0.5f);
            TrackFrame ahead = track.GetWorldFrame(Wrap(trackT + lookAhead / length));
            Vector3 up = bike.transform.up;
            Vector3 toTarget = Vector3.ProjectOnPlane(ahead.position + ahead.right * lane - pos, up);
            float alpha = Vector3.SignedAngle(Vector3.ProjectOnPlane(bike.transform.forward, up), toTarget, up);
            float available = AIDriverMath.AvailableSteerRate(speed, p.steerRate, p.highSpeedSteerFactor, p.maxSpeed);
            float target = AIDriverMath.PursuitSteer(alpha, toTarget.magnitude, Mathf.Max(speed, 8f), available) * steerGain;
            aiSteer = Mathf.Lerp(aiSteer, Mathf.Clamp(target, -1f, 1f), 1f - Mathf.Exp(-steerSmoothing * dt));

            // Speed: straight-line target, limited by the turns ahead (a Turbo still adds on top)
            cornerTimer -= dt;
            if (cornerTimer <= 0f)
            {
                cornerTimer = 0.1f;
                cornerLimit = ScanCorners(here, speed, length, p);
            }
            // Flat out: the bike's real top speed including the tuck bonus and a running Turbo
            float topSpeed = p.maxSpeed * (1f + (tuck ? p.tuckSpeedBonus : 0f)) * (1f + bike.BoostFactor);
            float targetSpeed = Mathf.Min(topSpeed * speedFactor, cornerLimit);
            bool straight = cornerLimit >= topSpeed * speedFactor;
            // Full throttle when nothing is ahead (ThrottleFor eases off near the target and would never quite get there)
            Throttle = straight ? 1f : AIDriverMath.ThrottleFor(targetSpeed, speed, p.maxSpeed);
            Brake = Mathf.Clamp01((speed - targetSpeed - 3f) * 0.1f);
            driveTuck = tuck && straight ? 1f : 0f;
        }

        TrackFrame Follow(Vector3 pos, float length)
        {
            TrackFrame f = track.GetWorldFrame(trackT);
            for (int i = 0; i < 2; i++)
            {
                float along = Vector3.Dot(pos - f.position, f.forward);
                if (Mathf.Abs(along) < 0.05f) break;
                trackT = Wrap(trackT + along / length);
                f = track.GetWorldFrame(trackT);
            }
            if (Vector3.Distance(pos, f.position) > 15f)
            {
                // Lost (e.g. after a respawn): full search once
                trackT = track.GetNearestT(pos, out _);
                f = track.GetWorldFrame(trackT);
            }
            return f;
        }

        float ScanCorners(in TrackFrame here, float speed, float length, HoverbikeProfile p)
        {
            float scan = Mathf.Max(40f, speed * 2.5f);
            float step = scan / CornerSamples;
            float limit = float.MaxValue;
            TrackFrame prev = here;
            for (int i = 1; i <= CornerSamples; i++)
            {
                float d = step * i;
                TrackFrame next = track.GetWorldFrame(Wrap(trackT + d / length));
                float yaw = Mathf.Asin(Mathf.Clamp(Vector3.Dot(next.forward, prev.right), -1f, 1f)) * Mathf.Rad2Deg;
                float cornerSpeed = AIDriverMath.CornerSpeed(Mathf.Abs(yaw) / step, p.steerRate * cornerMargin, p.highSpeedSteerFactor, p.maxSpeed);
                limit = Mathf.Min(limit, AIDriverMath.SpeedToBrakeTo(cornerSpeed, d - step, brakingDecel));
                prev = next;
            }
            return limit;
        }

        float Wrap(float t) => track.IsClosed ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);

        /// <summary>Gives the bike back to the player at once.</summary>
        public void Disengage()
        {
            timeLeft = 0f;
            UntilStopped = false;
            if (bike != null && bike.input == this) bike.input = player;
        }

        void OnDisable() => Disengage();
    }
}
