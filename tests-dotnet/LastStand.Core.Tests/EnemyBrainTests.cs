using LastStand.Core.Content;
using LastStand.Core.Enemies;
using LastStand.Core.Math;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class EnemyBrainTests
    {
        [Test]
        public void ChasesStraightTowardPlayerAtMoveSpeed()
        {
            var b = new EnemyBrain(PrototypeContent.Walker());
            b.Activate(PrototypeContent.Walker());
            b.Tick(new Float2(0f, 0f), new Float2(10f, 0f), true, 0.02f);
            Assert.That(b.State, Is.EqualTo(EnemyState.Chasing));
            Assert.That(b.DesiredVelocity.X, Is.EqualTo(1.4f).Within(1e-5f));
            Assert.That(b.DesiredVelocity.Y, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void StartsDormantUntilActivated()
        {
            var b = new EnemyBrain(PrototypeContent.Walker());
            Assert.That(b.State, Is.EqualTo(EnemyState.Dormant));
            Assert.That(b.Tick(Float2.Zero, Float2.Right * 0.1f, true, 1f), Is.False);
        }

        [Test]
        public void AttackLandsAfterWindupIfPlayerStillInRange()
        {
            var d = PrototypeContent.Walker(); // windup 0.4, range 0.9
            var b = new EnemyBrain(d);
            b.Activate(d);
            var near = new Float2(0.5f, 0f);
            Assert.That(b.Tick(Float2.Zero, near, true, 0.02f), Is.False);
            Assert.That(b.State, Is.EqualTo(EnemyState.WindingUp));
            Assert.That(b.DesiredVelocity, Is.EqualTo(Float2.Zero));
            Assert.That(b.Tick(Float2.Zero, near, true, 0.3f), Is.False);
            Assert.That(b.Tick(Float2.Zero, near, true, 0.11f), Is.True);
            Assert.That(b.State, Is.EqualTo(EnemyState.Recovering));
        }

        [Test]
        public void PlayerWhoStepsAwayDuringWindupIsNotHit()
        {
            var d = PrototypeContent.Walker();
            var b = new EnemyBrain(d);
            b.Activate(d);
            b.Tick(Float2.Zero, new Float2(0.5f, 0f), true, 0.02f);
            Assert.That(b.Tick(Float2.Zero, new Float2(3f, 0f), true, 0.5f), Is.False);
            Assert.That(b.State, Is.EqualTo(EnemyState.Recovering));
        }

        [Test]
        public void ResumesChaseAfterCooldown()
        {
            var d = PrototypeContent.Walker();
            var b = new EnemyBrain(d);
            b.Activate(d);
            b.Tick(Float2.Zero, new Float2(0.5f, 0f), true, 0.02f);
            b.Tick(Float2.Zero, new Float2(0.5f, 0f), true, 0.5f);
            b.Tick(Float2.Zero, new Float2(5f, 0f), true, d.AttackCooldown + 0.01f);
            Assert.That(b.State, Is.EqualTo(EnemyState.Chasing));
        }

        [Test]
        public void DeadEnemyDoesNothing()
        {
            var b = new EnemyBrain(PrototypeContent.Runner());
            b.Activate(PrototypeContent.Runner());
            b.Kill();
            Assert.That(b.Tick(Float2.Zero, new Float2(0.1f, 0f), true, 5f), Is.False);
            Assert.That(b.DesiredVelocity, Is.EqualTo(Float2.Zero));
        }

        [Test]
        public void RunnerIsFasterThanWalker()
        {
            Assert.That(PrototypeContent.Runner().MoveSpeed, Is.GreaterThan(PrototypeContent.Walker().MoveSpeed * 2f));
        }

        [Test]
        public void StopsChasingWhenPlayerDead()
        {
            var b = new EnemyBrain(PrototypeContent.Walker());
            b.Activate(PrototypeContent.Walker());
            b.Tick(Float2.Zero, new Float2(10f, 0f), false, 0.02f);
            Assert.That(b.DesiredVelocity, Is.EqualTo(Float2.Zero));
        }

        [Test]
        public void PrototypeDefinitionsAreValid()
        {
            Assert.DoesNotThrow(() => PrototypeContent.Walker().Validate());
            Assert.DoesNotThrow(() => PrototypeContent.Runner().Validate());
            Assert.Throws<System.ArgumentException>(() => new EnemyDefinition { MaxHealth = 0f }.Validate());
        }
    }
}
