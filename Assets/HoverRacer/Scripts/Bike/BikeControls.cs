using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// What a <see cref="HoverbikeController"/> reads every physics step: Steer (-1..1), Throttle, Brake, Tuck (0..1).
    /// Who fills in the values does not matter to the bike - the player (<see cref="BikeInput"/>)
    /// or the computer (<see cref="AIDriver"/>). That way AI bikes use exactly the same physics as the player.
    /// </summary>
    public abstract class BikeControls : MonoBehaviour
    {
        public float Steer { get; protected set; }
        public float Throttle { get; protected set; }
        public float Brake { get; protected set; }
        public float Tuck { get; protected set; }

        /// <summary>Set by the RaceManager after the finish: the bike ignores the throttle and rolls out (steering and brake still work).</summary>
        public bool Coasting { get; set; }

        /// <summary>
        /// Set by the RaceManager when this bike crossed the line after its last lap: it no longer races
        /// (no extras, not a target for weapons). It may still drive an honour lap before it stops.
        /// </summary>
        public bool RaceOver { get; set; }

        /// <summary>
        /// Extra deceleration (m/s²) while <see cref="Coasting"/>, on top of the normal drag, until the bike stands still.
        /// 0 = the bike only rolls out by its drag.
        /// </summary>
        public float StopDeceleration { get; set; }

        /// <summary>Top speed (m/s) for a calm honour lap: the throttle fades out near this speed. 0 = no limit.</summary>
        public float SpeedLimit { get; set; }

        /// <summary>
        /// Set by the RaceManager during the start countdown: the bike stays on its grid slot
        /// (no thrust, no steering, no rolling) until "Go".
        /// </summary>
        public bool HeldAtStart { get; set; }

        /// <summary>Copies the race-state flags above from another controller (used when the autopilot takes over).</summary>
        public void CopyRaceState(BikeControls from)
        {
            Coasting = from.Coasting;
            RaceOver = from.RaceOver;
            StopDeceleration = from.StopDeceleration;
            SpeedLimit = from.SpeedLimit;
            HeldAtStart = from.HeldAtStart;
        }
    }
}
