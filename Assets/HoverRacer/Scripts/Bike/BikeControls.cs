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
    }
}
