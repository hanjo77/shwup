namespace HoverRacer
{
    /// <summary>The three calls of the start countdown ("Ready!", "Set!", "Go!"). None = nothing shown.</summary>
    public enum CountdownStep
    {
        None = 0,
        Ready = 1,
        Set = 2,
        Go = 3,
    }

    /// <summary>
    /// Timing of the pre-race countdown, without any Unity objects (so EditMode tests can check it).
    /// Timeline: lead-in (silence, the scene settles) - "Ready" - one step later "Set" - one step later "Go".
    /// The bikes are held until "Go"; the "Go" text stays on screen a little longer while everyone launches.
    /// </summary>
    public class RaceCountdown
    {
        /// <summary>Seconds of calm before "Ready" (loading hitches, the player looks around).</summary>
        public readonly float LeadIn;
        /// <summary>Seconds between two calls.</summary>
        public readonly float StepSeconds;
        /// <summary>Seconds "Go" stays on screen after the release.</summary>
        public readonly float GoShownSeconds;

        float elapsed;

        public RaceCountdown(float leadIn, float stepSeconds, float goShownSeconds)
        {
            LeadIn = leadIn < 0f ? 0f : leadIn;
            StepSeconds = stepSeconds < 0.1f ? 0.1f : stepSeconds;
            GoShownSeconds = goShownSeconds < 0f ? 0f : goShownSeconds;
        }

        /// <summary>Seconds since the countdown began.</summary>
        public float Elapsed => elapsed;

        /// <summary>Time of "Go" = the moment the bikes are released.</summary>
        public float ReleaseTime => LeadIn + 2f * StepSeconds;

        /// <summary>True until "Go": the bikes must stay on the grid.</summary>
        public bool Holding => elapsed < ReleaseTime;

        /// <summary>True until the "Go" text is gone (nothing left to do after that).</summary>
        public bool Running => elapsed < ReleaseTime + GoShownSeconds;

        /// <summary>The call shown right now.</summary>
        public CountdownStep Shown => StepAt(elapsed);

        /// <summary>Seconds since the shown call began (for the pop-in animation), 0 when nothing is shown.</summary>
        public float ShownAge
        {
            get
            {
                CountdownStep step = Shown;
                return step == CountdownStep.None ? 0f : elapsed - StartOf(step);
            }
        }

        /// <summary>When a call begins, in seconds after the countdown started.</summary>
        public float StartOf(CountdownStep step) => LeadIn + ((int)step - 1) * StepSeconds;

        /// <summary>The call shown at <paramref name="time"/> seconds after the start.</summary>
        public CountdownStep StepAt(float time)
        {
            if (time < LeadIn) return CountdownStep.None;
            if (time < LeadIn + StepSeconds) return CountdownStep.Ready;
            if (time < ReleaseTime) return CountdownStep.Set;
            if (time < ReleaseTime + GoShownSeconds) return CountdownStep.Go;
            return CountdownStep.None;
        }

        /// <summary>
        /// Moves the countdown on by <paramref name="deltaTime"/>. Returns the call that began during this step
        /// (play its sound now), otherwise None. "Go" is never skipped, even after a long frame.
        /// </summary>
        public CountdownStep Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return CountdownStep.None;
            float before = elapsed;
            elapsed += deltaTime;
            if (before < ReleaseTime && elapsed >= ReleaseTime) return CountdownStep.Go;
            if (before < StartOf(CountdownStep.Set) && elapsed >= StartOf(CountdownStep.Set)) return CountdownStep.Set;
            if (before < LeadIn && elapsed >= LeadIn) return CountdownStep.Ready;
            return CountdownStep.None;
        }
    }
}
