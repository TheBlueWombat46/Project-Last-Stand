using System;
using System.Collections.Generic;
using LastStand.Core.Random;

namespace LastStand.Core.Spawning
{
    public sealed class StallMonitorSettings
    {
        public bool Enabled = true;
        /// <summary>Seconds an enemy must stay in view without taking damage to count as stalled.</summary>
        public float StallSeconds = 15f;
        /// <summary>Share of alive enemies that must be stalled before resetting (0.5 = a majority).</summary>
        public float MajorityFraction = 0.5f;
        public int MinResets = 1;
        public int MaxResets = 2;
        /// <summary>Seconds after a reset before the next one can happen.</summary>
        public float Cooldown = 15f;
        /// <summary>Below this many alive enemies the monitor does nothing (a lone enemy is not a stall).</summary>
        public int MinAlive = 4;
    }

    /// <summary>
    /// Breaks up enemy "trains" (playtest 1): tracks, per enemy, how long it has been in the player's view
    /// without taking damage. When more than a majority of alive enemies have been like that for
    /// StallSeconds, it picks 1–2 of them at random to reset (the adapter moves them back to a spawn point
    /// outside view, keeping type and health, with no reward), then waits Cooldown before the next reset.
    /// </summary>
    public sealed class StallMonitor
    {
        private readonly Dictionary<int, float> _idleInView = new Dictionary<int, float>();
        private readonly List<int> _keys = new List<int>();
        private readonly List<int> _stalled = new List<int>();
        private float _cooldownRemaining;

        public StallMonitorSettings Settings { get; }
        public int TotalResets { get; private set; }

        public StallMonitor(StallMonitorSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public void Register(int enemyId) => _idleInView[enemyId] = 0f;
        public void Unregister(int enemyId) => _idleInView.Remove(enemyId);
        public int Tracked => _idleInView.Count;

        /// <summary>Taking damage resets that enemy's stall time.</summary>
        public void NotifyDamaged(int enemyId)
        {
            if (_idleInView.ContainsKey(enemyId)) _idleInView[enemyId] = 0f;
        }

        public float IdleTime(int enemyId) => _idleInView.TryGetValue(enemyId, out float t) ? t : 0f;

        /// <summary>Advances one enemy's timer. Leaving view resets it.</summary>
        public void UpdateEnemy(int enemyId, bool inView, float dt)
        {
            if (!_idleInView.TryGetValue(enemyId, out float t)) return;
            _idleInView[enemyId] = inView ? t + dt : 0f;
        }

        /// <summary>
        /// Call once per tick after <see cref="UpdateEnemy"/> for all enemies. Fills <paramref name="toReset"/>
        /// with enemy ids to reset (empty most of the time) and resets their timers.
        /// </summary>
        public void Evaluate(float dt, Rng rng, List<int> toReset)
        {
            toReset.Clear();
            if (_cooldownRemaining > 0f) _cooldownRemaining = MathF.Max(0f, _cooldownRemaining - dt);
            if (!Settings.Enabled || _cooldownRemaining > 0f) return;

            int alive = _idleInView.Count;
            if (alive < Settings.MinAlive) return;

            _stalled.Clear();
            foreach (var kv in _idleInView)
                if (kv.Value >= Settings.StallSeconds) _stalled.Add(kv.Key);
            if (_stalled.Count <= alive * Settings.MajorityFraction) return;

            // Sort for determinism: dictionary order is not guaranteed.
            _stalled.Sort();
            int min = System.Math.Max(1, Settings.MinResets);
            int max = System.Math.Max(min, Settings.MaxResets);
            int count = System.Math.Min(_stalled.Count, rng.Range(min, max + 1));
            for (int i = 0; i < count; i++)
            {
                int pick = rng.Range(i, _stalled.Count);
                int tmp = _stalled[i];
                _stalled[i] = _stalled[pick];
                _stalled[pick] = tmp;
                toReset.Add(_stalled[i]);
                _idleInView[_stalled[i]] = 0f;
            }
            TotalResets += count;
            _cooldownRemaining = Settings.Cooldown;
        }

        public void Clear()
        {
            _idleInView.Clear();
            _cooldownRemaining = 0f;
        }
    }
}
