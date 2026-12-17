using System;
using System.Collections.Generic;
using LastStand.Core.Spawning;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>M1 spawn timer, archetype table and spawn-point rules (P3, AC-M1-02).</summary>
    [CreateAssetMenu(menuName = "Last Stand/Spawn Data", fileName = "SpawnData")]
    public sealed class SpawnData : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public EnemyData enemy;
            [Min(0f)] public float weight = 1f;
            [Tooltip("Run time in seconds before this archetype can appear.")]
            [Min(0f)] public float availableAfter;
        }

        [Header("Timer")]
        [Min(0f)] public float initialDelay = 2f;
        [Min(0.05f)] public float interval = 1.5f;
        [Min(0.05f)] public float minInterval = 0.4f;
        [Min(0f)] public float intervalDecayPerMinute = 0.3f;
        [Min(1)] public int perWave = 1;
        [Min(1)] public int maxAlive = 40;

        [Header("Table")]
        public List<Entry> entries = new List<Entry>();

        [Header("Spawn points")]
        [Tooltip("Points inside the camera view expanded by this margin are skipped.")]
        [Min(0f)] public float viewMargin = 1f;
        [Min(0f)] public float minDistanceFromPlayer = 6f;
        [Tooltip("Random offset so a wave does not stack on one point.")]
        [Min(0f)] public float jitter = 0.4f;

        public SpawnTimerSettings ToTimerSettings() => new SpawnTimerSettings
        {
            InitialDelay = initialDelay,
            Interval = interval,
            MinInterval = minInterval,
            IntervalDecayPerMinute = intervalDecayPerMinute,
            PerWave = perWave,
            MaxAlive = maxAlive,
        };

        public SpawnTable ToTable()
        {
            var list = new List<SpawnTableEntry>(entries.Count);
            foreach (Entry e in entries)
            {
                if (e.enemy == null) throw new InvalidOperationException($"{name}: spawn entry without enemy");
                list.Add(new SpawnTableEntry { EnemyId = e.enemy.id, Weight = e.weight, AvailableAfter = e.availableAfter });
            }
            return new SpawnTable(list);
        }

        public void CopyTimerFrom(SpawnTimerSettings s)
        {
            initialDelay = s.InitialDelay;
            interval = s.Interval;
            minInterval = s.MinInterval;
            intervalDecayPerMinute = s.IntervalDecayPerMinute;
            perWave = s.PerWave;
            maxAlive = s.MaxAlive;
        }
    }
}
