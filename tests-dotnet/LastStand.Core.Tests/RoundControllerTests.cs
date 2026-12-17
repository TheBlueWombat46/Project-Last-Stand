using LastStand.Core.Run;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class RoundControllerTests
    {
        [Test]
        public void TimedWaves_TwoMinutesCombatThenThirtySecondBreakThenCombat()
        {
            var r = new RoundController(new RoundSettings { Mode = RoundMode.TimedWaves, CombatSeconds = 120f, BreakSeconds = 30f });
            int ended = 0, started = 0;
            r.CombatEnded += _ => ended++;
            r.CombatStarted += _ => started++;

            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat));
            Assert.That(r.SpawningAllowed, Is.True);
            r.Tick(119.9f);
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat));
            r.Tick(0.2f);
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Break));
            Assert.That(r.SpawningAllowed, Is.False);
            Assert.That(ended, Is.EqualTo(1));
            Assert.That(r.TimeRemaining, Is.EqualTo(30f).Within(0.01f));
            r.Tick(30f);
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat));
            Assert.That(r.Round, Is.EqualTo(2));
            Assert.That(r.SpawningAllowed, Is.True);
            Assert.That(started, Is.EqualTo(1));
        }

        [Test]
        public void TimedWaves_SpawnsAreNotCapped()
        {
            var r = new RoundController(new RoundSettings { Mode = RoundMode.TimedWaves });
            Assert.That(r.ConsumeSpawns(5), Is.EqualTo(5));
            r.NotifyEnemyKilled();
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat));
        }

        [Test]
        public void ClearRounds_EndWhenAllRoundEnemiesKilled()
        {
            var r = new RoundController(new RoundSettings { Mode = RoundMode.ClearRounds, FirstRoundEnemies = 3, EnemiesAddedPerRound = 2, RoundDelaySeconds = 10f });
            Assert.That(r.TimeRemaining, Is.EqualTo(-1f));
            Assert.That(r.ConsumeSpawns(5), Is.EqualTo(3));
            Assert.That(r.SpawningAllowed, Is.False);
            r.Tick(500f);
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat)); // no timer
            r.NotifyEnemyKilled(); r.NotifyEnemyKilled();
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat));
            r.NotifyEnemyKilled();
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Break));
            r.Tick(9.9f);
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Break));
            r.Tick(0.2f);
            Assert.That(r.Round, Is.EqualTo(2));
            Assert.That(r.RoundSpawnsRemaining, Is.EqualTo(5));
        }

        [Test]
        public void ClearRounds_KillsBeforeAllSpawnedDoNotEndRound()
        {
            var r = new RoundController(new RoundSettings { Mode = RoundMode.ClearRounds, FirstRoundEnemies = 4 });
            r.ConsumeSpawns(2);
            r.NotifyEnemyKilled(); r.NotifyEnemyKilled();
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat));
            Assert.That(r.SpawningAllowed, Is.True);
        }

        [Test]
        public void ClearRounds_DebugTimeLimitEndsRound()
        {
            var r = new RoundController(new RoundSettings { Mode = RoundMode.ClearRounds, DebugRoundTimeLimit = 20f });
            r.Tick(20.1f);
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Break));
        }

        [Test]
        public void SkipPhaseAdvances()
        {
            var r = new RoundController(new RoundSettings());
            r.SkipPhase();
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Break));
            r.SkipPhase();
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Combat));
            Assert.That(r.Round, Is.EqualTo(2));
        }

        [Test]
        public void KillsDuringBreakAreIgnored()
        {
            var r = new RoundController(new RoundSettings { Mode = RoundMode.ClearRounds, FirstRoundEnemies = 1 });
            r.ConsumeSpawns(1);
            r.NotifyEnemyKilled();
            r.NotifyEnemyKilled();
            Assert.That(r.Phase, Is.EqualTo(RoundPhase.Break));
        }
    }
}
