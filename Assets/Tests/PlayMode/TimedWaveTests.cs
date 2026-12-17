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
    /// Playtest 1 break periods, in the real room with shortened timers: enemies spawn during combat,
    /// combat end removes them all with no kill credit, nothing spawns during the break, spawning resumes after.
    /// </summary>
    public class TimedWaveTests
    {
        [UnityTest]
        public IEnumerator TimedWave_ClearsWithoutCredit_BreaksThenResumes()
        {
            yield return SceneManager.LoadSceneAsync("CombatRoom", LoadSceneMode.Single);
            var game = Object.FindFirstObjectByType<CombatRoomGame>();
            Assert.IsNotNull(game);
            Assert.AreEqual(RoundMode.TimedWaves, game.Rounds.Settings.Mode, "Timed waves are the default mode");
            Assert.AreEqual(RoundPhase.Combat, game.Rounds.Phase);

            // Shorten the phases for the test (runtime settings object, the asset is not touched).
            game.Rounds.Settings.CombatSeconds = 6f;
            game.Rounds.Settings.BreakSeconds = 3f;
            game.Player.GodMode = true;

            game.SpawnEnemies("walker", 3);
            float t = 0f;
            while (t < 5f && game.Enemies.AliveCount < 4)
            {
                yield return null;
                t += Time.deltaTime;
            }
            Assert.GreaterOrEqual(game.Enemies.AliveCount, 4, "Spawner added no enemies during combat");

            int killsBefore = game.Session.Log.TotalKills;
            while (game.Rounds.Phase == RoundPhase.Combat) yield return null;

            Assert.AreEqual(RoundPhase.Break, game.Rounds.Phase);
            Assert.AreEqual(0, game.Enemies.AliveCount, "Combat end should remove every enemy");
            Assert.AreEqual(killsBefore, game.Session.Log.TotalKills, "Cleared enemies must not count as kills");
            Assert.IsTrue(HasEvent(game, RunEventType.CombatEnded));
            Assert.IsTrue(HasEvent(game, RunEventType.EnemiesCleared));

            // Nothing spawns during the break.
            t = 0f;
            while (t < 2f)
            {
                yield return null;
                t += Time.deltaTime;
                Assert.AreEqual(0, game.Enemies.AliveCount, "An enemy spawned during the break");
            }

            while (game.Rounds.Phase == RoundPhase.Break) yield return null;
            Assert.AreEqual(2, game.Rounds.Round);
            Assert.IsTrue(HasEvent(game, RunEventType.CombatStarted));

            t = 0f;
            while (t < 4f && game.Enemies.AliveCount == 0)
            {
                yield return null;
                t += Time.deltaTime;
            }
            Assert.Greater(game.Enemies.AliveCount, 0, "Spawning did not resume after the break");
        }

        private static bool HasEvent(CombatRoomGame game, RunEventType type)
        {
            foreach (RunEvent e in game.Session.Log.Events)
                if (e.Type == type) return true;
            return false;
        }
    }
}
