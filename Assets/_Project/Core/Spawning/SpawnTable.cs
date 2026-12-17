using System;
using System.Collections.Generic;
using LastStand.Core.Random;

namespace LastStand.Core.Spawning
{
    public sealed class SpawnTableEntry
    {
        public string EnemyId;
        public float Weight = 1f;
        /// <summary>Run time in seconds before this archetype can appear (e.g. runners after a minute).</summary>
        public float AvailableAfter;
    }

    /// <summary>Weighted archetype pick, filtered by run time.</summary>
    public sealed class SpawnTable
    {
        private readonly List<SpawnTableEntry> _entries;

        public SpawnTable(IEnumerable<SpawnTableEntry> entries)
        {
            _entries = new List<SpawnTableEntry>(entries ?? throw new ArgumentNullException(nameof(entries)));
            foreach (var e in _entries)
            {
                if (string.IsNullOrEmpty(e.EnemyId)) throw new ArgumentException("SpawnTable entry without EnemyId");
                if (e.Weight < 0f) throw new ArgumentException($"{e.EnemyId}: negative weight");
            }
        }

        public IReadOnlyList<SpawnTableEntry> Entries => _entries;

        /// <returns>The chosen enemy id, or null if nothing is available yet.</returns>
        public string Pick(float runTime, Rng rng)
        {
            float total = 0f;
            for (int i = 0; i < _entries.Count; i++)
                if (runTime >= _entries[i].AvailableAfter) total += _entries[i].Weight;
            if (total <= 0f) return null;

            float roll = rng.NextFloat() * total;
            string last = null;
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (runTime < e.AvailableAfter || e.Weight <= 0f) continue;
                last = e.EnemyId;
                if (roll < e.Weight) return e.EnemyId;
                roll -= e.Weight;
            }
            return last; // float rounding fallback
        }
    }
}
