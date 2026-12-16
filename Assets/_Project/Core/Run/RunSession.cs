using System;
using LastStand.Core.Random;

namespace LastStand.Core.Run
{
    public enum RunOutcome
    {
        InProgress,
        Died,
        Quit,
    }

    /// <summary>
    /// One run: seed, clock, RNG streams and the event log. Restart creates a fresh session.
    /// M1 has no XP, points or Director (ROADMAP M1 exclusions).
    /// </summary>
    public sealed class RunSession
    {
        public ulong Seed { get; }
        public string BuildId { get; }
        public RngStreams Rng { get; }
        public RunEventLog Log { get; }
        public float Time { get; private set; }
        public RunOutcome Outcome { get; private set; } = RunOutcome.InProgress;
        public bool IsOver => Outcome != RunOutcome.InProgress;

        public RunSession(ulong seed, string buildId)
        {
            Seed = seed;
            BuildId = buildId ?? "dev";
            Rng = new RngStreams(seed);
            Log = new RunEventLog(BuildId, seed);
            Log.Add(0f, RunEventType.RunStarted);
        }

        public void Tick(float dt)
        {
            if (!IsOver) Time += dt;
        }

        public void End(RunOutcome outcome, string cause = null)
        {
            if (IsOver || outcome == RunOutcome.InProgress) return;
            Outcome = outcome;
            if (outcome == RunOutcome.Died) Log.Add(Time, RunEventType.PlayerDied, cause);
            Log.Add(Time, RunEventType.RunEnded, outcome.ToString());
        }

        /// <summary>A seed from the clock, for runs that were not given one.</summary>
        public static ulong NewSeed() => (ulong)DateTime.UtcNow.Ticks ^ 0x5DEECE66DUL;
    }
}
