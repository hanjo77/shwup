using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Computer opponent. Sits on a hoverbike instead of <see cref="BikeInput"/> and "presses the buttons":
    /// the bike uses exactly the same physics as the player, the AI only decides Steer/Throttle/Brake.
    ///
    /// How it drives:
    /// 1. It knows where it is on the spline (t) and follows a point a bit further ahead ("pure pursuit").
    /// 2. It scans the track ahead for turns and slows down early enough to make them.
    /// 3. It wanders slowly across the track, swerves around bikes in front and catches up a little
    ///    when far behind (rubber banding) - all tunable below.
    /// Cheap on purpose (Quest): no raycasts of its own, the turn scan runs only 10x per second.
    /// </summary>
    [DefaultExecutionOrder(-50)] // decide before the HoverbikeController applies the input in FixedUpdate
    [RequireComponent(typeof(HoverbikeController))]
    public class AIDriver : BikeControls
    {
        public TrackGenerator track;
        public RaceManager race;

        [Header("Skill")]
        [Tooltip("Share of the bike's top speed the AI aims for on straights (1 = full speed)")]
        [Range(0.5f, 1.1f)] public float speedFactor = 0.9f;
        [Tooltip("How much of the possible turn rate the AI dares to use (lower = brakes earlier and more)")]
        [Range(0.3f, 1f)] public float cornerMargin = 0.8f;
        [Tooltip("Deceleration the AI expects when braking for a turn (m/s²). Lower = brakes earlier")]
        public float brakingDecel = 25f;
        [Tooltip("Steering strength. 1 = exactly the computed turn, higher = sharper but twitchier")]
        [Range(0.5f, 3f)] public float steerGain = 1.3f;
        [Tooltip("Steering smoothing (higher = more direct)")]
        public float steerSmoothing = 8f;
        [Tooltip("Reaction time at the start (s)")]
        public float launchDelay = 0.4f;

        [Header("Racing line")]
        [Tooltip("Preferred sideways position on the track (m, + = right)")]
        public float preferredLane = 0f;
        [Tooltip("How far the AI drifts around its preferred lane (m)")]
        public float laneWander = 2.5f;
        [Tooltip("How fast it drifts (lower = calmer)")]
        public float wanderSpeed = 0.08f;
        [Tooltip("Speed of lane changes (m/s)")]
        public float laneChangeSpeed = 4f;
        [Tooltip("Look-ahead time for steering (s)")]
        public float lookAheadTime = 0.5f;
        [Tooltip("Minimum look-ahead distance (m)")]
        public float minLookAhead = 10f;
        [Tooltip("How far ahead turns are scanned (s at the current speed)")]
        public float cornerScanTime = 2.5f;

        [Header("Steering fuzziness (0 = clean line)")]
        [Tooltip("Quick, small sway of the aim point to the sides (m). Makes the line look less perfect. Set by the league")]
        [Range(0f, 3f)] public float steerWobble = 0f;
        [Tooltip("How fast the sway goes back and forth (roughly per second)")]
        public float wobbleSpeed = 0.7f;
        [Tooltip("Reaction delay of the steering (s): the AI steers for what it saw this long ago. Set by the league")]
        [Range(0f, 0.3f)] public float steerDelay = 0f;

        [Header("Other bikes")]
        [Tooltip("Bikes closer than this in front are avoided (m)")]
        public float avoidDistance = 20f;
        [Tooltip("Sideways gap the AI keeps to bikes in front (m)")]
        public float avoidWidth = 2.5f;
        [Tooltip("Blocking: when the player is close behind, move into the player's line (0 = never, 1 = hard). Set by the league")]
        [Range(0f, 1f)] public float blocking = 0f;
        [Tooltip("The player counts as 'close behind' up to this distance (m)")]
        public float blockDistance = 25f;

        [Header("Catch-up (rubber banding)")]
        [Tooltip("Max. speed change depending on the gap to the player. 0.06 = up to 6% faster when behind, 6% slower when ahead. 0 = off")]
        [Range(0f, 0.3f)] public float rubberBand = 0.06f;
        [Tooltip("Gap (m) at which the full catch-up effect is reached")]
        public float rubberBandDistance = 250f;

        [Header("Extras")]
        [Tooltip("Seconds the AI waits before it uses a new extra (random between 0.5x and 1.5x)")]
        public float itemReactionTime = 1.5f;
        [Tooltip("Below this energy share the AI turns its extra into energy instead of using it")]
        [Range(0f, 1f)] public float convertBelowEnergy = 0.3f;
        [Tooltip("Below this energy share the AI raises a shield at once")]
        [Range(0f, 1f)] public float shieldBelowEnergy = 0.6f;
        [Tooltip("Chance that a missile or shockwave gets fired at all (otherwise it becomes energy). Set by the league")]
        [Range(0f, 1f)] public float weaponUse = 1f;
        [Tooltip("0 = Turbo only on straights, 1 = also into gentle turns. Set by the league")]
        [Range(0f, 1f)] public float turboDaring = 0f;
        [Tooltip("Chance that a weapon is saved for the player: the missile only flies at the player, the shockwave " +
                 "only goes off near the player (0 = fire at anybody). Set by the league")]
        [Range(0f, 1f)] public float targetPlayer = 0f;
        [Tooltip("A weapon saved for the player is fired at anybody after this many seconds (so it is not held forever)")]
        public float huntPatience = 10f;

        [Header("Respawn")]
        [Tooltip("Respawn after being nearly stopped for this long (s)")]
        public float stuckTime = 3f;

        /// <summary>Progress in laps (same scale as <see cref="RaceManager.TotalProgress"/>).</summary>
        public float TotalProgress => laps.Total;
        public int Lap => laps.Lap;
        /// <summary>Crossed the line after the last lap (then stops, or drives an honour lap first when it won).</summary>
        public bool Finished { get; private set; }
        /// <summary>Won the race and is on the calm honour lap.</summary>
        public bool OnHonourLap { get; private set; }
        public int FinishPosition { get; private set; }

        HoverbikeController bike;
        readonly LapTracker laps = new LapTracker();
        float trackT;          // own position on the spline, followed incrementally (cheaper than GetNearestT)
        float lastSafeT;
        float lane;            // current target lane (m)
        float lateral;         // actual sideways position (m)
        float cornerSpeedLimit = float.MaxValue;
        float cornerTimer;
        float launchTime;
        float stuckTimer;
        float noiseSeed;
        float itemReadyAt;
        ItemDefinition seenItem;
        bool fireThisWeapon;   // rolled once per picked-up weapon (weaponUse)
        bool huntPlayer;       // rolled once per picked-up weapon (targetPlayer)
        float wobbleSeed;
        float[] steerHistory;  // ring buffer of past steering wishes (steerDelay)
        int steerHistoryIndex;
        bool placed;

        const int CornerSamples = 6;

        void Awake()
        {
            bike = GetComponent<HoverbikeController>();
            noiseSeed = Random.value * 100f;
            wobbleSeed = Random.value * 100f + 200f;
        }

        void Start()
        {
            if (placed || track == null) return;
            // Not placed by a RaceManager: start where we stand
            trackT = track.GetNearestT(transform.position, out _);
            ResetState(trackT, preferredLane);
        }

        /// <summary>Called by the <see cref="RaceManager"/> at the start: put the bike onto its grid slot.</summary>
        public void PlaceOnGrid(float t, float lateralOffset)
        {
            if (bike == null) bike = GetComponent<HoverbikeController>();
            if (race != null) race.PlaceBike(bike, t, lateralOffset);
            ResetState(t, lateralOffset);
            placed = true;
        }

        void ResetState(float t, float laneNow)
        {
            trackT = t;
            lastSafeT = t;
            lane = laneNow;
            laps.Reset(t);
            Finished = false;
            OnHonourLap = false;
            Coasting = false;
            RaceOver = false;
            StopDeceleration = 0f;
            SpeedLimit = 0f;
            launchTime = Time.time + launchDelay;
            stuckTimer = 0f;
            cornerTimer = 0f;
            if (steerHistory != null) System.Array.Clear(steerHistory, 0, steerHistory.Length);
        }

        void FixedUpdate()
        {
            if (track == null || bike == null || bike.Profile == null) return;
            // Start countdown: the launch delay only begins at "Go" (also keeps the stuck check quiet on the grid)
            if (HeldAtStart) launchTime = Time.time + launchDelay;
            float dt = Time.fixedDeltaTime;
            HoverbikeProfile p = bike.Profile;
            float length = Mathf.Max(1f, track.Length);
            Vector3 pos = bike.transform.position;
            float speed = bike.Speed;

            // --- 1. Where am I? Follow t incrementally and check the distance to the centre ---
            TrackFrame here = FollowTrack(pos, length, out float distanceFromCentre);
            lateral = Vector3.Dot(pos - here.position, here.right);
            if (bike.IsGrounded) lastSafeT = trackT;
            bool lapDone = laps.Sample(trackT, track.IsClosed);
            if (!Finished && race != null && laps.Lap > race.TotalLaps)
            {
                Finished = true;
                FinishPosition = race.RegisterFinish();
                OnHonourLap = race.winnerHonourLap && FinishPosition == 1;
                race.BikeFinished(bike, this, OnHonourLap);
            }
            else if (OnHonourLap && lapDone)
            {
                // Back at the line after the honour lap: now stop like everybody else
                OnHonourLap = false;
                race.StopBike(this);
            }

            if (NeedsRespawn(distanceFromCentre, speed, dt))
            {
                Respawn();
                return;
            }

            // --- 2. Where do I want to be across the track? ---
            float halfRoom = Mathf.Max(0f, here.width * 0.5f - 2f);
            float wander = (Mathf.PerlinNoise(noiseSeed, Time.time * wanderSpeed) * 2f - 1f) * laneWander;
            float laneTarget = Mathf.Clamp(preferredLane + wander + AvoidOtherBikes(pos, here), -halfRoom, halfRoom);
            // Stopping after the race: pull over to the edge of the track (the side it is on already), out of the way
            if (Coasting && RaceOver) laneTarget = (lane < 0f ? -1f : 1f) * halfRoom;
            lane = Mathf.MoveTowards(lane, laneTarget, laneChangeSpeed * dt);

            // --- 3. Steering: aim at a point ahead on the chosen lane ---
            float lookAhead = Mathf.Max(minLookAhead, speed * lookAheadTime);
            TrackFrame ahead = track.GetWorldFrame(WrapT(trackT + lookAhead / length));
            // Steering fuzziness: a quick Perlin sway of the aim point (on top of the slow lane wander above)
            float wobble = steerWobble > 0f ? (Mathf.PerlinNoise(wobbleSeed, Time.time * wobbleSpeed) * 2f - 1f) * steerWobble : 0f;
            Vector3 target = ahead.position + ahead.right * (lane + wobble);
            Vector3 up = bike.transform.up;
            Vector3 toTarget = Vector3.ProjectOnPlane(target - pos, up);
            float alpha = Vector3.SignedAngle(Vector3.ProjectOnPlane(bike.transform.forward, up), toTarget, up);
            float available = AIDriverMath.AvailableSteerRate(speed, p.steerRate, p.highSpeedSteerFactor, p.maxSpeed);
            float steerTarget = AIDriverMath.PursuitSteer(alpha, toTarget.magnitude, Mathf.Max(speed, 8f), available) * steerGain;
            steerTarget = DelayedSteer(steerTarget, dt);
            Steer = Mathf.Lerp(Steer, Mathf.Clamp(steerTarget, -1f, 1f), 1f - Mathf.Exp(-steerSmoothing * dt));

            // --- 4. Speed: straight-line target, limited by the turns ahead ---
            cornerTimer -= dt;
            if (cornerTimer <= 0f)
            {
                cornerTimer = 0.1f;
                cornerSpeedLimit = ScanCorners(here, speed, length, p);
            }
            float straightSpeed = p.maxSpeed * speedFactor * CatchUpFactor(length);
            if (SpeedLimit > 0f) straightSpeed = Mathf.Min(straightSpeed, SpeedLimit); // honour lap
            if (!RaceOver) UseItems(straightSpeed);
            float targetSpeed = Mathf.Min(straightSpeed * (1f + bike.BoostFactor), cornerSpeedLimit);

            if (Time.time < launchTime)
            {
                Throttle = 0f;
                Brake = 0f;
            }
            else
            {
                Throttle = AIDriverMath.ThrottleFor(targetSpeed, speed, p.maxSpeed);
                Brake = Mathf.Clamp01((speed - targetSpeed - 3f) * 0.1f);
            }
            Tuck = 0f;
        }

        /// <summary>
        /// Reaction delay: stores this step's steering wish and returns the one from <see cref="steerDelay"/> seconds ago.
        /// A ring buffer = fixed-size array where the write position goes round in a circle, so nothing is allocated per step.
        /// </summary>
        float DelayedSteer(float steerNow, float dt)
        {
            int steps = Mathf.RoundToInt(steerDelay / Mathf.Max(0.001f, dt));
            if (steps <= 0) return steerNow;
            if (steerHistory == null || steerHistory.Length != steps)
            {
                steerHistory = new float[steps]; // only when the delay changes (once per race)
                for (int i = 0; i < steps; i++) steerHistory[i] = steerNow;
                steerHistoryIndex = 0;
            }
            float old = steerHistory[steerHistoryIndex]; // written 'steps' steps ago
            steerHistory[steerHistoryIndex] = steerNow;
            steerHistoryIndex = (steerHistoryIndex + 1) % steps;
            return old;
        }

        /// <summary>
        /// Simple extra tactics: low energy = convert, Turbo only when no turn is coming,
        /// Shield when energy runs low or after a short think.
        /// </summary>
        void UseItems(float straightSpeed)
        {
            ItemHolder items = bike.Items;
            if (items == null || items.Held == null) { seenItem = null; return; }
            if (items.Held != seenItem)
            {
                seenItem = items.Held;
                itemReadyAt = Time.time + itemReactionTime * Random.Range(0.5f, 1.5f);
                fireThisWeapon = Random.value < weaponUse;
                huntPlayer = Random.value < targetPlayer;
            }
            if (!items.CanUse || Time.time < launchTime) return;

            float energy = bike.Energy != null ? bike.Energy.Fraction : 1f;
            if (energy < convertBelowEnergy && items.Convert()) return;

            bool weapon = items.Held.type == ItemType.Missile || items.Held.type == ItemType.Shockwave;
            if (weapon && !fireThisWeapon)
            {
                // Calm leagues: no shooting - turn it into energy (or keep it when the energy is full)
                if (Time.time >= itemReadyAt) items.Convert();
                return;
            }

            switch (items.Held.type)
            {
                case ItemType.Turbo:
                    // Corner limit at (or above) the straight-line speed = nothing to brake for in the next seconds
                    // turboDaring lowers that bar: 1 = also when a gentle turn (down to 80% of the straight speed) comes
                    if (Time.time >= itemReadyAt && cornerSpeedLimit >= straightSpeed * (0.98f - 0.18f * turboDaring)) items.Use();
                    break;
                case ItemType.Shield:
                    if (energy < shieldBelowEnergy || Time.time >= itemReadyAt + 2f) items.Use();
                    break;
                case ItemType.Missile:
                {
                    // Only fire with somebody to hit (when hunting: only the player, until the patience runs out)
                    if (Time.time < itemReadyAt || race == null) break;
                    HoverbikeController victim = race.FindTargetAhead(bike, items.Held.range);
                    if (victim != null && (!Hunting || victim == race.bike)) items.Use();
                    break;
                }
                case ItemType.Shockwave:
                    if (Time.time >= itemReadyAt && OtherBikeWithin(items.Held.range * 0.8f, Hunting)) items.Use();
                    break;
                case ItemType.Autopilot:
                    // The AI drives itself already: turn it into energy (or just spend it when the energy is full)
                    if (Time.time >= itemReadyAt && !items.Convert()) items.Use();
                    break;
                default:
                    if (Time.time >= itemReadyAt) items.Use();
                    break;
            }
        }

        readonly List<HoverbikeController> nearBikes = new List<HoverbikeController>();
        readonly List<float> nearTotals = new List<float>();

        /// <summary>Saving the current weapon for the player (and still patient).</summary>
        bool Hunting => huntPlayer && race != null && race.bike != null && Time.time < itemReadyAt + huntPatience;

        bool OtherBikeWithin(float radius, bool playerOnly = false)
        {
            if (race == null) return false;
            race.GetRacers(nearBikes, nearTotals);
            foreach (HoverbikeController other in nearBikes)
                if (other != null && other != bike && (!playerOnly || other == race.bike) && (other.transform.position - bike.transform.position).sqrMagnitude < radius * radius)
                    return true;
            return false;
        }

        /// <summary>Moves trackT to the point next to the bike (2 Newton-like steps) and returns the frame there.</summary>
        TrackFrame FollowTrack(Vector3 pos, float length, out float distance)
        {
            TrackFrame f = track.GetWorldFrame(trackT);
            for (int i = 0; i < 2; i++)
            {
                float along = Vector3.Dot(pos - f.position, f.forward);
                if (Mathf.Abs(along) < 0.05f) break;
                trackT = WrapT(trackT + along / length);
                f = track.GetWorldFrame(trackT);
            }
            distance = Vector3.Distance(pos, f.position);
            if (distance > 15f)
            {
                // Lost (e.g. pushed off or a crossing in the layout): full search once
                trackT = track.GetNearestT(pos, out distance);
                f = track.GetWorldFrame(trackT);
            }
            return f;
        }

        bool NeedsRespawn(float distanceFromCentre, float speed, float dt)
        {
            float maxAir = race != null ? race.MaxAirTime : 2.5f;
            float maxDist = race != null ? race.maxDistanceFromTrack : 40f;
            // Standing still after the race is the plan, not being stuck
            if (Time.time > launchTime + 1f && speed < 3f && !Coasting) stuckTimer += dt;
            else stuckTimer = 0f;
            return bike.TimeAirborne > maxAir || distanceFromCentre > maxDist || stuckTimer > stuckTime;
        }

        void Respawn()
        {
            float t = track.SafeRespawnT(lastSafeT); // never in front of a jump gap
            if (race != null)
            {
                race.PlaceBike(bike, t, 0f);
                race.ChargeRespawn(bike); // same energy cost as the player
            }
            else
            {
                TrackFrame f = track.GetWorldFrame(t);
                bike.Teleport(f.position + f.up * bike.Profile.hoverHeight, Quaternion.LookRotation(f.forward, f.up));
            }
            trackT = t;
            lane = 0f;
            stuckTimer = 0f;
            Steer = 0f;
            launchTime = Time.time; // no extra delay after a respawn
        }

        /// <summary>Sideways shift (m) that moves the target lane away from bikes just in front.</summary>
        float AvoidOtherBikes(Vector3 pos, in TrackFrame here)
        {
            if (race == null) return 0f;
            float shift = 0f;
            shift += AvoidOne(race.bike, pos, here);
            foreach (AIDriver other in race.opponents)
                if (other != null && other != this) shift += AvoidOne(other.bike, pos, here);
            return shift + BlockPlayer(pos, here);
        }

        /// <summary>
        /// Aggressive leagues: when the player is close behind, drift into the player's line so they
        /// have to go around. Only the AI steers - nothing pushes the player's bike.
        /// </summary>
        float BlockPlayer(Vector3 pos, in TrackFrame here)
        {
            if (blocking <= 0f || race == null || race.bike == null || race.bike == bike || RaceOver) return 0f;
            Vector3 rel = race.bike.transform.position - pos;
            float behind = -Vector3.Dot(rel, here.forward);
            if (behind <= 0f || behind > blockDistance) return 0f;
            float playerLane = lateral + Vector3.Dot(rel, here.right);
            float closeness = 1f - behind / blockDistance;
            // Move towards the player's lane (lane changes stay limited by laneChangeSpeed)
            return (playerLane - lane) * blocking * closeness;
        }

        float AvoidOne(HoverbikeController other, Vector3 pos, in TrackFrame here)
        {
            if (other == null || other == bike) return 0f;
            Vector3 rel = other.transform.position - pos;
            float ahead = Vector3.Dot(rel, here.forward);
            if (ahead <= 0f || ahead > avoidDistance) return 0f;
            float otherLane = lateral + Vector3.Dot(rel, here.right);
            float diff = lane - otherLane;
            if (Mathf.Abs(diff) >= avoidWidth) return 0f;
            // Pass on the side we are already on; dead centre -> towards the track centre
            float side = Mathf.Abs(diff) > 0.1f ? Mathf.Sign(diff) : (otherLane > 0f ? -1f : 1f);
            float closeness = 1f - ahead / avoidDistance;
            return side * (avoidWidth - Mathf.Abs(diff)) * (0.5f + closeness);
        }

        /// <summary>Highest speed now that still lets us brake down for every turn in the scan range.</summary>
        float ScanCorners(in TrackFrame here, float speed, float length, HoverbikeProfile p)
        {
            float scan = Mathf.Max(40f, speed * cornerScanTime);
            float step = scan / CornerSamples;
            float limit = float.MaxValue;
            TrackFrame prev = here;
            for (int i = 1; i <= CornerSamples; i++)
            {
                float d = step * i;
                TrackFrame next = track.GetWorldFrame(WrapT(trackT + d / length));
                // Turn angle between two samples, measured in the plane of the road (loops pitch, they don't turn)
                float yaw = Mathf.Asin(Mathf.Clamp(Vector3.Dot(next.forward, prev.right), -1f, 1f)) * Mathf.Rad2Deg;
                float curvature = Mathf.Abs(yaw) / step; // degrees per metre
                float cornerSpeed = AIDriverMath.CornerSpeed(curvature, p.steerRate * cornerMargin, p.highSpeedSteerFactor, p.maxSpeed);
                // We are (d - step) metres away from the start of that piece and can brake until then
                limit = Mathf.Min(limit, AIDriverMath.SpeedToBrakeTo(cornerSpeed, d - step, brakingDecel));
                prev = next;
            }
            return limit;
        }

        /// <summary>Slower when ahead of the player, faster when behind.</summary>
        float CatchUpFactor(float length)
        {
            if (race == null || rubberBand <= 0f) return 1f;
            float gapMeters = (laps.Total - race.TotalProgress) * length;
            return 1f - rubberBand * Mathf.Clamp(gapMeters / Mathf.Max(1f, rubberBandDistance), -1f, 1f);
        }

        float WrapT(float t) => track.IsClosed ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);

        void OnDrawGizmosSelected()
        {
            if (track == null || !Application.isPlaying) return;
            float length = Mathf.Max(1f, track.Length);
            float lookAhead = Mathf.Max(minLookAhead, (bike != null ? bike.Speed : 0f) * lookAheadTime);
            TrackFrame ahead = track.GetWorldFrame(WrapT(trackT + lookAhead / length));
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, ahead.position + ahead.right * lane);
            Gizmos.DrawWireSphere(ahead.position + ahead.right * lane, 0.5f);
        }
    }
}
