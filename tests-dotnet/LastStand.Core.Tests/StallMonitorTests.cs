using System.Collections.Generic;
using LastStand.Core.Random;
using LastStand.Core.Spawning;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class StallMonitorTests
    {
        private static StallMonitor Make(out List<int> buf)
        {
            buf = new List<int>();
            var m = new StallMonitor(new StallMonitorSettings { StallSeconds = 15f, MajorityFraction = 0.5f, MinResets = 1, MaxResets = 2, Cooldown = 15f, MinAlive = 4 });
            for (int i = 1; i <= 10; i++) m.Register(i);
            return m;
        }

        private static void Advance(StallMonitor m, float seconds, System.Func<int, bool> inView, Rng rng, List<int> buf, List<int> allResets)
        {
            for (float t = 0; t < seconds; t += 0.1f)
            {
                for (int i = 1; i <= 10; i++) m.UpdateEnemy(i, inView(i), 0.1f);
                m.Evaluate(0.1f, rng, buf);
                allResets.AddRange(buf);
            }
        }

        [Test]
        public void MajorityIdleInViewFor15sResetsOneOrTwo()
        {
            var m = Make(out var buf);
            var resets = new List<int>();
            Advance(m, 14.8f, _ => true, new Rng(1), buf, resets);
            Assert.That(resets, Is.Empty);
            Advance(m, 0.5f, _ => true, new Rng(1), buf, resets);
            Assert.That(resets.Count, Is.InRange(1, 2));
            Assert.That(m.IdleTime(resets[0]), Is.LessThan(1f));
        }

        [Test]
        public void CooldownPreventsBackToBackResets()
        {
            var m = Make(out var buf);
            var resets = new List<int>();
            var rng = new Rng(3);
            Advance(m, 15.2f, _ => true, rng, buf, resets);
            int first = resets.Count;
            Advance(m, 14f, _ => true, rng, buf, resets);
            Assert.That(resets.Count, Is.EqualTo(first));
            Advance(m, 1.5f, _ => true, rng, buf, resets);
            Assert.That(resets.Count, Is.GreaterThan(first));
        }

        [Test]
        public void MinorityStalledDoesNothing()
        {
            var m = Make(out var buf);
            var resets = new List<int>();
            Advance(m, 30f, i => i <= 5, new Rng(1), buf, resets); // exactly half is not a majority
            Assert.That(resets, Is.Empty);
        }

        [Test]
        public void DamageAndLeavingViewResetTheTimer()
        {
            var m = Make(out var buf);
            m.UpdateEnemy(1, true, 10f);
            m.NotifyDamaged(1);
            Assert.That(m.IdleTime(1), Is.EqualTo(0f));
            m.UpdateEnemy(2, true, 10f);
            m.UpdateEnemy(2, false, 0.1f);
            Assert.That(m.IdleTime(2), Is.EqualTo(0f));
        }

        [Test]
        public void EnemiesBeingShotNeverCountAsStalled()
        {
            var m = Make(out var buf);
            var resets = new List<int>();
            var rng = new Rng(1);
            for (float t = 0; t < 60f; t += 0.1f)
            {
                for (int i = 1; i <= 10; i++)
                {
                    m.UpdateEnemy(i, true, 0.1f);
                    if (i <= 6 && ((int)(t * 10) % 50 == 0)) m.NotifyDamaged(i); // 6 of 10 hit every 5 s
                }
                m.Evaluate(0.1f, rng, buf);
                resets.AddRange(buf);
            }
            Assert.That(resets, Is.Empty);
        }

        [Test]
        public void TooFewEnemiesOrDisabledDoesNothing()
        {
            var buf = new List<int>();
            var m = new StallMonitor(new StallMonitorSettings { MinAlive = 4 });
            m.Register(1); m.Register(2); m.Register(3);
            for (int i = 1; i <= 3; i++) m.UpdateEnemy(i, true, 100f);
            m.Evaluate(0.1f, new Rng(1), buf);
            Assert.That(buf, Is.Empty);

            var off = Make(out var buf2);
            off.Settings.Enabled = false;
            for (int i = 1; i <= 10; i++) off.UpdateEnemy(i, true, 100f);
            off.Evaluate(0.1f, new Rng(1), buf2);
            Assert.That(buf2, Is.Empty);
        }

        [Test]
        public void SameSeedSamePicks()
        {
            var a = Make(out var ba);
            var b = Make(out var bb);
            for (int i = 1; i <= 10; i++) { a.UpdateEnemy(i, true, 20f); b.UpdateEnemy(i, true, 20f); }
            a.Evaluate(0.1f, new Rng(9), ba);
            b.Evaluate(0.1f, new Rng(9), bb);
            Assert.That(ba, Is.EqualTo(bb));
        }

        [Test]
        public void UnregisteredEnemiesAreIgnored()
        {
            var m = Make(out _);
            m.Unregister(3);
            m.UpdateEnemy(3, true, 50f);
            Assert.That(m.IdleTime(3), Is.EqualTo(0f));
            Assert.That(m.Tracked, Is.EqualTo(9));
        }
    }
}
