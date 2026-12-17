using LastStand.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastStand.Tests.EditMode
{
    /// <summary>
    /// Design targets from playtests, checked against the real data assets (the source of truth for tuning).
    /// Playtest 1 (2026-12-17): at the start a walker dies in 2 pistol shots and a runner in 1.
    /// </summary>
    public class TuningTargetTests
    {
        private const string DataRoot = "Assets/_Project/Data";

        [TestCase("Enemies/Walker.asset", 2)]
        [TestCase("Enemies/Runner.asset", 1)]
        public void PistolShotsToKill_MatchesPlaytestTarget(string enemyPath, int expectedShots)
        {
            var pistol = AssetDatabase.LoadAssetAtPath<WeaponData>($"{DataRoot}/Weapons/Pistol.asset");
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyData>($"{DataRoot}/{enemyPath}");
            Assert.IsNotNull(pistol, "Pistol data asset missing");
            Assert.IsNotNull(enemy, $"{enemyPath} missing");

            int shots = Mathf.CeilToInt(enemy.maxHealth / (pistol.damage * pistol.pellets));
            Assert.AreEqual(expectedShots, shots,
                $"{enemy.id}: {enemy.maxHealth} HP vs pistol {pistol.damage} damage takes {shots} shot(s)");
        }
    }
}
