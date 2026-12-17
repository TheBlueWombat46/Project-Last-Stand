using LastStand.Core.Run;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>
    /// Combat/break pacing (playtest 1). Field names match Core <see cref="RoundSettings"/>.
    /// TimedWaves is tested first; ClearRounds is the comparison.
    /// </summary>
    [CreateAssetMenu(menuName = "Last Stand/Round Data", fileName = "RoundData")]
    public sealed class RoundData : ScriptableObject
    {
        public RoundMode mode = RoundMode.TimedWaves;

        [Header("Timed waves")]
        [Min(1f)] public float combatSeconds = 120f;
        [Min(0f)] public float breakSeconds = 30f;

        [Header("Clear rounds")]
        [Min(0f)] public float roundDelaySeconds = 10f;
        [Min(1)] public int firstRoundEnemies = 20;
        [Min(0)] public int enemiesAddedPerRound = 6;
        [Tooltip("Debug only: when > 0, a clear round also ends after this many seconds.")]
        [Min(0f)] public float debugRoundTimeLimit;

        [Header("Break")]
        [Tooltip("Stand-in for re-equipping until stations exist: refill ammo when a break starts.")]
        public bool refillAmmoOnBreak = true;

        public RoundSettings ToSettings() => new RoundSettings
        {
            Mode = mode,
            CombatSeconds = combatSeconds,
            BreakSeconds = breakSeconds,
            RoundDelaySeconds = roundDelaySeconds,
            FirstRoundEnemies = firstRoundEnemies,
            EnemiesAddedPerRound = enemiesAddedPerRound,
            DebugRoundTimeLimit = debugRoundTimeLimit,
            RefillAmmoOnBreak = refillAmmoOnBreak,
        };

        public void CopyFrom(RoundSettings s)
        {
            mode = s.Mode;
            combatSeconds = s.CombatSeconds;
            breakSeconds = s.BreakSeconds;
            roundDelaySeconds = s.RoundDelaySeconds;
            firstRoundEnemies = s.FirstRoundEnemies;
            enemiesAddedPerRound = s.EnemiesAddedPerRound;
            debugRoundTimeLimit = s.DebugRoundTimeLimit;
            refillAmmoOnBreak = s.RefillAmmoOnBreak;
        }
    }
}
