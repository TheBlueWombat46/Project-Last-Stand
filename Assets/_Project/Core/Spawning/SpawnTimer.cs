using System;

namespace LastStand.Core.Spawning
{
    /// <summary>Settings for the M1 spawn timer (the Director replaces this in M3).</summary>
    public sealed class SpawnTimerSettings
    {
        public float InitialDelay = 2f;
        public float Interval = 1.5f;        // seconds between spawn waves at t = 0
        public float MinInterval = 0.4f;
        public float IntervalDecayPerMinute = 0.3f;
        public int PerWave = 1;
        public int MaxAlive = 40;            // raise for the X-2 horde stress test
    }

    /// <summary>
    /// Emits spawn requests on a shrinking interval, never above MaxAlive. Deterministic: no randomness.
    /// </summary>
    public sealed class SpawnTimer
    {
        public SpawnTimerSettings Settings { get; }
        public float Elapsed { get; private set; }
        public bool Enabled { get; set; } = true;

        private float _untilNext;

        public SpawnTimer(SpawnTimerSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Reset();
        }

        public void Reset()
        {
            Elapsed = 0f;
            _untilNext = Settings.InitialDelay;
        }

        public float CurrentInterval =>
            MathF.Max(Settings.MinInterval, Settings.Interval - Settings.IntervalDecayPerMinute * (Elapsed / 60f));

        /// <returns>How many enemies to spawn this tick.</returns>
        public int Tick(float dt, int aliveCount)
        {
            Elapsed += dt;
            if (!Enabled) return 0;
            _untilNext -= dt;
            int toSpawn = 0;
            // Loop so a long frame cannot silently drop waves; cap per tick to avoid a burst after a hitch.
            int guard = 0;
            while (_untilNext <= 0f && guard++ < 4)
            {
                toSpawn += Settings.PerWave;
                _untilNext += CurrentInterval;
            }
            if (_untilNext <= 0f) _untilNext = CurrentInterval;
            int room = System.Math.Max(0, Settings.MaxAlive - aliveCount);
            return System.Math.Min(toSpawn, room);
        }
    }
}
