using System;

namespace LastStand.Core.Run
{
    public enum RoundMode
    {
        /// <summary>Fixed combat timer, then a break. Enemies left at the end die with no reward.</summary>
        TimedWaves,
        /// <summary>A round ends when all of its enemies are dead; the next starts after a short delay.</summary>
        ClearRounds,
    }

    public enum RoundPhase
    {
        Combat,
        Break,
    }

    public sealed class RoundSettings
    {
        public RoundMode Mode = RoundMode.TimedWaves;

        // TimedWaves (test first, per playtest 1)
        public float CombatSeconds = 120f;
        public float BreakSeconds = 30f;

        // ClearRounds
        public float RoundDelaySeconds = 10f;
        public int FirstRoundEnemies = 20;
        public int EnemiesAddedPerRound = 6;
        /// <summary>Debug only: when > 0, ClearRounds also ends a round after this many seconds.</summary>
        public float DebugRoundTimeLimit;

        /// <summary>Stand-in for re-equipping until stations exist (M3): refill ammo when a break starts.</summary>
        public bool RefillAmmoOnBreak = true;
    }

    /// <summary>
    /// Combat/break pacing for the M1 experiment. Pure state machine: the adapter enables the spawner
    /// while <see cref="SpawningAllowed"/> is true, and reacts to the events.
    /// </summary>
    public sealed class RoundController
    {
        public RoundSettings Settings { get; }
        public RoundPhase Phase { get; private set; } = RoundPhase.Combat;
        public int Round { get; private set; } = 1;
        public float PhaseElapsed { get; private set; }

        /// <summary>ClearRounds: enemies this round may still spawn.</summary>
        public int RoundSpawnsRemaining { get; private set; }
        /// <summary>ClearRounds: enemies this round not yet killed.</summary>
        public int RoundEnemiesRemaining { get; private set; }

        /// <summary>Raised when combat ends. TimedWaves: the adapter kills all enemies with no reward.</summary>
        public event Action<int> CombatEnded;
        /// <summary>Raised when a new combat phase begins (round number).</summary>
        public event Action<int> CombatStarted;

        public RoundController(RoundSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            BeginCombat(1);
        }

        public bool SpawningAllowed => Phase == RoundPhase.Combat &&
            (Settings.Mode == RoundMode.TimedWaves || RoundSpawnsRemaining > 0);

        /// <summary>Seconds left in the current phase, or -1 when the phase has no timer.</summary>
        public float TimeRemaining
        {
            get
            {
                if (Phase == RoundPhase.Break)
                    return MathF.Max(0f, BreakDuration - PhaseElapsed);
                if (Settings.Mode == RoundMode.TimedWaves)
                    return MathF.Max(0f, Settings.CombatSeconds - PhaseElapsed);
                if (Settings.DebugRoundTimeLimit > 0f)
                    return MathF.Max(0f, Settings.DebugRoundTimeLimit - PhaseElapsed);
                return -1f;
            }
        }

        private float BreakDuration => Settings.Mode == RoundMode.TimedWaves ? Settings.BreakSeconds : Settings.RoundDelaySeconds;

        public int EnemiesForRound(int round) =>
            System.Math.Max(1, Settings.FirstRoundEnemies + Settings.EnemiesAddedPerRound * (round - 1));

        public void Tick(float dt)
        {
            PhaseElapsed += dt;
            if (Phase == RoundPhase.Combat)
            {
                bool timedOut = Settings.Mode == RoundMode.TimedWaves
                    ? PhaseElapsed >= Settings.CombatSeconds
                    : Settings.DebugRoundTimeLimit > 0f && PhaseElapsed >= Settings.DebugRoundTimeLimit;
                if (timedOut) EndCombat();
            }
            else if (PhaseElapsed >= BreakDuration)
            {
                BeginCombat(Round + 1);
            }
        }

        /// <summary>The adapter spawned <paramref name="count"/> enemies this round. Returns how many it may actually spawn.</summary>
        public int ConsumeSpawns(int requested)
        {
            if (!SpawningAllowed || requested <= 0) return 0;
            if (Settings.Mode == RoundMode.TimedWaves) return requested;
            int granted = System.Math.Min(requested, RoundSpawnsRemaining);
            RoundSpawnsRemaining -= granted;
            return granted;
        }

        /// <summary>An enemy that belongs to this round died (killed, not cleared by a phase end).</summary>
        public void NotifyEnemyKilled()
        {
            if (Settings.Mode != RoundMode.ClearRounds || Phase != RoundPhase.Combat) return;
            if (RoundEnemiesRemaining > 0) RoundEnemiesRemaining--;
            if (RoundEnemiesRemaining == 0 && RoundSpawnsRemaining == 0) EndCombat();
        }

        /// <summary>Debug: jump straight to the end of the current phase.</summary>
        public void SkipPhase()
        {
            if (Phase == RoundPhase.Combat) EndCombat();
            else BeginCombat(Round + 1);
        }

        private void EndCombat()
        {
            Phase = RoundPhase.Break;
            PhaseElapsed = 0f;
            RoundSpawnsRemaining = 0;
            RoundEnemiesRemaining = 0;
            CombatEnded?.Invoke(Round);
        }

        private void BeginCombat(int round)
        {
            Round = round;
            Phase = RoundPhase.Combat;
            PhaseElapsed = 0f;
            int n = Settings.Mode == RoundMode.ClearRounds ? EnemiesForRound(round) : 0;
            RoundSpawnsRemaining = n;
            RoundEnemiesRemaining = n;
            if (round > 1) CombatStarted?.Invoke(round);
        }
    }
}
