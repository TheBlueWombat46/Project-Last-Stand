using LastStand.Core.Math;
using LastStand.Core.Movement;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class PlayerMovementTests
    {
        private static MovementSettings S() => new MovementSettings
        {
            WalkSpeed = 4f, SprintEnabled = true, SprintMultiplier = 1.5f, Acceleration = 40f, Deceleration = 40f,
        };

        private static Float2 Run(PlayerMovement m, Float2 input, bool sprint, float seconds)
        {
            Float2 v = Float2.Zero;
            for (float t = 0; t < seconds; t += 0.02f) v = m.Step(input, sprint, 0.02f);
            return v;
        }

        [Test]
        public void ReachesWalkSpeed()
        {
            var v = Run(new PlayerMovement(S()), Float2.Right, false, 1f);
            Assert.That(v.Magnitude, Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void SprintMultipliesSpeed()
        {
            var m = new PlayerMovement(S());
            var v = Run(m, Float2.Right, true, 1f);
            Assert.That(v.Magnitude, Is.EqualTo(6f).Within(1e-4f));
            Assert.That(m.IsSprinting, Is.True);
        }

        [Test]
        public void DiagonalKeyboardInputIsNotFaster()
        {
            var v = Run(new PlayerMovement(S()), new Float2(1f, 1f), false, 1f);
            Assert.That(v.Magnitude, Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void AccelerationIsGradual()
        {
            var m = new PlayerMovement(S());
            var v = m.Step(Float2.Right, false, 0.05f);
            Assert.That(v.Magnitude, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void StopsWhenInputReleased_AndNoSprintWhenStanding()
        {
            var m = new PlayerMovement(S());
            Run(m, Float2.Right, true, 1f);
            var v = Run(m, Float2.Zero, true, 1f);
            Assert.That(v.Magnitude, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(m.IsSprinting, Is.False);
        }

        [Test]
        public void StaminaWhenEnabledEndsSprintThenRegenerates()
        {
            var s = S();
            s.UseStamina = true; s.StaminaMax = 1f; s.StaminaRegenPerSecond = 2f; s.StaminaRegenDelay = 0.2f;
            var m = new PlayerMovement(s);
            var v = Run(m, Float2.Right, true, 1.5f);
            Assert.That(m.IsSprinting, Is.False);
            Assert.That(v.Magnitude, Is.EqualTo(4f).Within(1e-4f));
            Run(m, Float2.Zero, false, 1f);
            Assert.That(m.Stamina, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void SprintIsOffByDefault()
        {
            var m = new PlayerMovement(new MovementSettings { WalkSpeed = 4f });
            var v = Run(m, Float2.Right, true, 1f);
            Assert.That(v.Magnitude, Is.EqualTo(4f).Within(1e-4f));
            Assert.That(m.IsSprinting, Is.False);
        }

        [Test]
        public void StaminaOffByDefaultSoSprintIsUnlimited()
        {
            var m = new PlayerMovement(S());
            Run(m, Float2.Right, true, 30f);
            Assert.That(m.IsSprinting, Is.True);
        }
    }
}
