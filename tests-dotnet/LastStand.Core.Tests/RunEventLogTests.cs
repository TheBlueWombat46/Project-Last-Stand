using System.Text.Json;
using LastStand.Core.Run;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class RunEventLogTests
    {
        [Test]
        public void CountsShotsHitsAndKillsPerWeapon()
        {
            var log = new RunEventLog("dev-1", 5);
            log.Add(1f, RunEventType.ShotFired, "shotgun");
            log.Add(1f, RunEventType.EnemyHit, "shotgun");
            log.Add(1f, RunEventType.EnemyHit, "shotgun");
            log.Add(1f, RunEventType.EnemyKilled, "walker", "shotgun");
            log.Add(2f, RunEventType.EnemyKilled, "runner", "pistol");
            Assert.That(log.ShotsFired("shotgun"), Is.EqualTo(1));
            Assert.That(log.Hits("shotgun"), Is.EqualTo(2));
            Assert.That(log.KillsWith("shotgun"), Is.EqualTo(1));
            Assert.That(log.KillsOf("runner"), Is.EqualTo(1));
            Assert.That(log.TotalKills, Is.EqualTo(2));
        }

        [Test]
        public void ShotsAndHitsAreCountedButNotListedByDefault()
        {
            var log = new RunEventLog("dev", 1);
            log.Add(0f, RunEventType.ShotFired, "rifle");
            log.Add(0f, RunEventType.EnemyHit, "rifle");
            Assert.That(log.Events.Count, Is.EqualTo(0));
        }

        [Test]
        public void EventCapDropsAndCountsOverflow()
        {
            var log = new RunEventLog("dev", 1, maxEvents: 3);
            for (int i = 0; i < 5; i++) log.Add(i, RunEventType.Note, "n");
            Assert.That(log.Events.Count, Is.EqualTo(3));
            Assert.That(log.DroppedEvents, Is.EqualTo(2));
        }

        [Test]
        public void JsonIsValidAndContainsSummary()
        {
            var session = new RunSession(99, "dev \"quoted\"");
            session.Log.Add(1f, RunEventType.ShotFired, "pistol");
            session.Log.Add(1.5f, RunEventType.EnemyKilled, "walker", "pistol");
            session.Log.Add(2f, RunEventType.PlayerDamaged, "walker", null, 12f);
            session.Tick(3.25f);
            session.End(RunOutcome.Died, "walker");

            using var doc = JsonDocument.Parse(session.Log.ToJson());
            var root = doc.RootElement;
            Assert.That(root.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(1));
            Assert.That(root.GetProperty("buildId").GetString(), Is.EqualTo("dev \"quoted\""));
            Assert.That(root.GetProperty("seed").GetString(), Is.EqualTo("99"));
            Assert.That(root.GetProperty("deathCause").GetString(), Is.EqualTo("walker"));
            Assert.That(root.GetProperty("endTime").GetDouble(), Is.EqualTo(3.25).Within(1e-3));
            Assert.That(root.GetProperty("damageTaken").GetDouble(), Is.EqualTo(12).Within(1e-3));
            Assert.That(root.GetProperty("killsByWeapon").GetProperty("pistol").GetInt32(), Is.EqualTo(1));
            Assert.That(root.GetProperty("events").GetArrayLength(), Is.EqualTo(5)); // started, kill, damaged, died, ended
        }

        [Test]
        public void SessionEndsOnceAndStopsClock()
        {
            var s = new RunSession(1, "dev");
            s.Tick(1f);
            s.End(RunOutcome.Died, "runner");
            s.End(RunOutcome.Quit);
            s.Tick(5f);
            Assert.That(s.Outcome, Is.EqualTo(RunOutcome.Died));
            Assert.That(s.Time, Is.EqualTo(1f));
        }
    }
}
