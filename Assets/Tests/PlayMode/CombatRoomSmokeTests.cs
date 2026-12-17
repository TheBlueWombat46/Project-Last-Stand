using System.Collections;
using LastStand.Core.Run;
using LastStand.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LastStand.Tests.PlayMode
{
    /// <summary>
    /// Loads the generated CombatRoom scene and runs it briefly. Any error or exception logged during the run
    /// fails the test (Unity Test Framework default), so this catches broken scene wiring.
    /// </summary>
    public class CombatRoomSmokeTests
    {
        [UnityTest]
        public IEnumerator CombatRoom_StartsSpawnsAndCountsKills()
        {
            yield return SceneManager.LoadSceneAsync("CombatRoom", LoadSceneMode.Single);
            var game = Object.FindFirstObjectByType<CombatRoomGame>();
            Assert.IsNotNull(game, "CombatRoomGame not found in the scene");
            Assert.IsFalse(game.Session.IsOver);
            Assert.IsNotNull(game.Player.Loadout.Active, "Player should hold a weapon");
            Assert.AreEqual("pistol", game.Player.Loadout.Active.Definition.Id, "Run starts holding the pistol");

            // Spawner: initial delay 2 s, then a wave every ~1.5 s.
            float t = 0f;
            while (t < 5f && game.Enemies.AliveCount == 0)
            {
                yield return null;
                t += Time.deltaTime;
            }
            Assert.Greater(game.Enemies.AliveCount, 0, "Spawner produced no enemies in 5 s");

            game.Enemies.SpawnerEnabled = false;
            game.SpawnEnemies("walker", 3);
            game.SpawnEnemies("runner", 2);
            int alive = game.Enemies.AliveCount;
            Assert.GreaterOrEqual(alive, 5);

            // Let them move for a moment, then kill everything through the debug path.
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            int before = game.Session.Log.TotalKills;
            game.KillAllEnemies();
            Assert.AreEqual(0, game.Enemies.AliveCount);
            Assert.AreEqual(before + alive, game.Session.Log.TotalKills);
            Assert.Greater(game.Session.Log.KillsOf("walker"), 0);

            // Pooled enemies come back cleanly.
            game.SpawnEnemies("walker", 2);
            Assert.AreEqual(2, game.Enemies.AliveCount);
            yield return null;
        }
    }
}
