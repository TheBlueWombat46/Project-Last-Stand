using LastStand.Core.Combat;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class HealthTests
    {
        [Test]
        public void DamageReducesHealthAndClampsAtZero()
        {
            var h = new Health(30f);
            Assert.That(h.TakeDamage(new DamageInfo(12f)), Is.EqualTo(12f));
            Assert.That(h.TakeDamage(new DamageInfo(50f)), Is.EqualTo(18f));
            Assert.That(h.Current, Is.EqualTo(0f));
            Assert.That(h.IsDead, Is.True);
        }

        [Test]
        public void DiedFiresExactlyOnceWithKillingBlow()
        {
            var h = new Health(10f);
            int deaths = 0;
            string weapon = null;
            h.Died += info => { deaths++; weapon = info.WeaponId; };
            h.TakeDamage(new DamageInfo(6f, "pistol"));
            h.TakeDamage(new DamageInfo(6f, "shotgun"));
            h.TakeDamage(new DamageInfo(6f, "rifle"));
            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(weapon, Is.EqualTo("shotgun"));
        }

        [Test]
        public void InvulnerabilityWindowBlocksDamageUntilItExpires()
        {
            var h = new Health(100f, 0.4f);
            h.TakeDamage(new DamageInfo(10f));
            Assert.That(h.TakeDamage(new DamageInfo(10f)), Is.EqualTo(0f));
            h.Tick(0.39f);
            Assert.That(h.TakeDamage(new DamageInfo(10f)), Is.EqualTo(0f));
            h.Tick(0.02f);
            Assert.That(h.TakeDamage(new DamageInfo(10f)), Is.EqualTo(10f));
            Assert.That(h.Current, Is.EqualTo(80f));
        }

        [Test]
        public void HealIsCappedAndDoesNotReviveTheDead()
        {
            var h = new Health(50f);
            h.TakeDamage(new DamageInfo(20f));
            Assert.That(h.Heal(100f), Is.EqualTo(20f));
            h.TakeDamage(new DamageInfo(100f));
            Assert.That(h.Heal(10f), Is.EqualTo(0f));
            Assert.That(h.IsDead, Is.True);
        }

        [Test]
        public void ResetRestoresFullHealthForPooledReuse()
        {
            var h = new Health(50f, 1f);
            h.TakeDamage(new DamageInfo(100f));
            h.Reset(80f);
            Assert.That(h.Current, Is.EqualTo(80f));
            Assert.That(h.IsInvulnerable, Is.False);
            Assert.That(h.IsDead, Is.False);
        }

        [Test]
        public void ZeroOrNegativeDamageIsIgnored()
        {
            var h = new Health(50f, 1f);
            Assert.That(h.TakeDamage(new DamageInfo(0f)), Is.EqualTo(0f));
            Assert.That(h.TakeDamage(new DamageInfo(-5f)), Is.EqualTo(0f));
            Assert.That(h.IsInvulnerable, Is.False);
        }
    }
}
