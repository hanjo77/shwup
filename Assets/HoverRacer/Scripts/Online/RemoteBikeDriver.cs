using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Another player's bike in an online race. It is one of the scene's opponent bikes with the AI taken out:
    /// no physics of its own (<see cref="HoverbikeController.BecomePuppet"/>), it is placed every frame where the
    /// <see cref="SnapshotBuffer"/> says the other player was a moment ago. Its Steer makes the model and the rider
    /// lean like on the other player's screen.
    /// </summary>
    public class RemoteBikeDriver : BikeControls
    {
        /// <summary>Player id of the owner (see <see cref="OnlinePeer.id"/>).</summary>
        public int PlayerId { get; private set; }
        /// <summary>Race progress in laps, as the owner reported it (for the race positions).</summary>
        public float TotalProgress { get; private set; }
        /// <summary>True once the owner crossed the line after the last lap.</summary>
        public bool Finished { get; private set; }

        readonly SnapshotBuffer buffer = new SnapshotBuffer();
        HoverbikeController bike;
        RaceManager race;
        float delay;

        public void Init(int playerId, HoverbikeController target, RaceManager owner, float interpolationDelay)
        {
            PlayerId = playerId;
            bike = target;
            race = owner;
            delay = interpolationDelay;
            bike.input = this;
            bike.BecomePuppet();
        }

        /// <summary>The network clock for the buffer: real seconds, so a paused game (time scale 0) doesn't freeze it.</summary>
        static float LocalClock => Time.realtimeSinceStartup;

        /// <summary>A state from the owner arrived (repeats are ignored by the buffer).</summary>
        public void Receive(in BikeNetState state) => buffer.Add(state, LocalClock);

        void Update()
        {
            if (bike == null || !buffer.Sample(LocalClock, delay, out BikeNetState s)) return;
            bike.SetPuppetPose(s.position, s.rotation, s.velocity);
            Steer = s.steer;
            TotalProgress = s.progress;
            if (s.finished && !Finished)
            {
                Finished = true;
                RaceOver = true; // no longer counts as racing (positions use the finish order from here on)
                if (race != null) race.RegisterFinish();
            }
        }
    }
}
