using System.Collections.Generic;
using LastStand.Core.Content;
using LastStand.Core.Math;
using LastStand.Core.Random;
using LastStand.Core.Spawning;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class SpawningTests
    {
        [Test]
        public void TimerWaitsForInitialDelayThenSpawnsOnInterval()
        {
            var t = new SpawnTimer(new SpawnTimerSettings { InitialDelay = 1f, Interval = 0.5f, IntervalDecayPerMinute = 0f, PerWave = 2, MaxAlive = 100 });
            Assert.That(t.Tick(0.9f, 0), Is.EqualTo(0));
            Assert.That(t.Tick(0.2f, 0), Is.EqualTo(2));
            Assert.That(t.Tick(0.3f, 0), Is.EqualTo(0));
            Assert.That(t.Tick(0.3f, 0), Is.EqualTo(2));
        }

        [Test]
        public void TimerNeverExceedsMaxAlive()
        {
            var t = new SpawnTimer(new SpawnTimerSettings { InitialDelay = 0f, Interval = 0.1f, PerWave = 5, MaxAlive = 10 });
            Assert.That(t.Tick(0.01f, 8), Is.EqualTo(2));
            Assert.That(t.Tick(0.2f, 10), Is.EqualTo(0));
        }

        [Test]
        public void IntervalShrinksOverTimeButNotBelowMinimum()
        {
            var t = new SpawnTimer(new SpawnTimerSettings { Interval = 1.5f, MinInterval = 0.4f, IntervalDecayPerMinute = 0.3f });
            Assert.That(t.CurrentInterval, Is.EqualTo(1.5f).Within(1e-5f));
            t.Tick(60f, 0);
            Assert.That(t.CurrentInterval, Is.EqualTo(1.2f).Within(1e-4f));
            t.Tick(600f, 0);
            Assert.That(t.CurrentInterval, Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void LongFrameDoesNotFloodSpawns()
        {
            var t = new SpawnTimer(new SpawnTimerSettings { InitialDelay = 0f, Interval = 0.1f, IntervalDecayPerMinute = 0f, PerWave = 1, MaxAlive = 1000 });
            Assert.That(t.Tick(5f, 0), Is.LessThanOrEqualTo(4));
        }

        [Test]
        public void DisabledTimerSpawnsNothing()
        {
            var t = new SpawnTimer(new SpawnTimerSettings { InitialDelay = 0f });
            t.Enabled = false;
            Assert.That(t.Tick(10f, 0), Is.EqualTo(0));
        }

        [Test]
        public void TableRespectsAvailabilityTime()
        {
            var table = PrototypeContent.SpawnTable();
            var rng = new Rng(7);
            for (int i = 0; i < 500; i++) Assert.That(table.Pick(10f, rng), Is.EqualTo("walker"));
        }

        [Test]
        public void TableFollowsWeightsRoughly()
        {
            var table = PrototypeContent.SpawnTable(); // walker 4 : runner 1
            var rng = new Rng(7);
            int runners = 0;
            const int n = 10000;
            for (int i = 0; i < n; i++) if (table.Pick(100f, rng) == "runner") runners++;
            Assert.That(runners / (float)n, Is.EqualTo(0.2f).Within(0.02f));
        }

        [Test]
        public void TableReturnsNullWhenNothingAvailable()
        {
            var table = new SpawnTable(new[] { new SpawnTableEntry { EnemyId = "late", AvailableAfter = 60f } });
            Assert.That(table.Pick(0f, new Rng(1)), Is.Null);
        }

        [Test]
        public void PickerAvoidsPointsInsideViewAndTooClose()
        {
            var points = new List<Float2> { new Float2(0f, 0f), new Float2(3f, 0f), new Float2(20f, 0f), new Float2(-20f, 5f) };
            var view = Rect2.FromCenter(Float2.Zero, new Float2(16f, 9f));
            var scratch = new List<int>();
            var rng = new Rng(3);
            for (int i = 0; i < 200; i++)
            {
                int p = SpawnPointPicker.Pick(points, Float2.Zero, view, 1f, 5f, rng, scratch);
                Assert.That(p, Is.EqualTo(2).Or.EqualTo(3));
            }
        }

        [Test]
        public void PickerFallsBackToFarthestPointWhenAllAreVisible()
        {
            var points = new List<Float2> { new Float2(1f, 0f), new Float2(4f, 0f), new Float2(-2f, 0f) };
            var view = Rect2.FromCenter(Float2.Zero, new Float2(40f, 40f));
            int p = SpawnPointPicker.Pick(points, Float2.Zero, view, 0f, 0f, new Rng(1), new List<int>());
            Assert.That(p, Is.EqualTo(1));
        }

        [Test]
        public void PickerReturnsMinusOneWithNoPoints()
        {
            Assert.That(SpawnPointPicker.Pick(new List<Float2>(), Float2.Zero, default, 0f, 0f, new Rng(1), new List<int>()), Is.EqualTo(-1));
        }
    }
}
