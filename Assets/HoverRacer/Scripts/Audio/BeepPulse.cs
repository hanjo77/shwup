namespace HoverRacer
{
    /// <summary>
    /// Timer for a periodic beep (autopilot, missile warning, low energy): beeps at once when the condition
    /// starts, then every <c>interval</c> seconds while it lasts, and starts over when it stops.
    /// Pure logic, so it can be tested without a scene.
    /// </summary>
    public struct BeepPulse
    {
        float untilNext;
        bool wasActive;

        /// <summary>Advances the timer; true = play the beep now.</summary>
        public bool Tick(float deltaTime, bool active, float interval)
        {
            if (!active) { wasActive = false; return false; }
            if (!wasActive)
            {
                wasActive = true;
                untilNext = interval;
                return true;
            }
            untilNext -= deltaTime;
            if (untilNext > 0f) return false;
            // Keep the rhythm even when a frame overshoots; never beep more than once per frame
            untilNext += interval > 0.05f ? interval : 0.05f;
            if (untilNext <= 0f) untilNext = interval;
            return true;
        }
    }
}
