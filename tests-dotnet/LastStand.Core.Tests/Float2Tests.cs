using LastStand.Core.Math;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    public class Float2Tests
    {
        [Test]
        public void NormalizedZeroIsZero() => Assert.That(Float2.Zero.Normalized, Is.EqualTo(Float2.Zero));

        [Test]
        public void RotateQuarterTurn()
        {
            var r = Float2.Right.Rotate(System.MathF.PI / 2f);
            Assert.That(r.X, Is.EqualTo(0f).Within(1e-6f));
            Assert.That(r.Y, Is.EqualTo(1f).Within(1e-6f));
        }

        [Test]
        public void MoveTowardsDoesNotOvershoot()
        {
            Assert.That(Float2.MoveTowards(Float2.Zero, new Float2(1f, 0f), 5f), Is.EqualTo(new Float2(1f, 0f)));
            Assert.That(Float2.MoveTowards(Float2.Zero, new Float2(10f, 0f), 2f).X, Is.EqualTo(2f).Within(1e-6f));
        }

        [Test]
        public void ClampMagnitude()
        {
            Assert.That(new Float2(3f, 4f).ClampMagnitude(1f).Magnitude, Is.EqualTo(1f).Within(1e-6f));
            Assert.That(new Float2(0.3f, 0.4f).ClampMagnitude(1f), Is.EqualTo(new Float2(0.3f, 0.4f)));
        }

        [Test]
        public void RectContainsAndExpand()
        {
            var r = Rect2.FromCenter(Float2.Zero, new Float2(4f, 2f));
            Assert.That(r.Contains(new Float2(2f, 1f)), Is.True);
            Assert.That(r.Contains(new Float2(2.5f, 0f)), Is.False);
            Assert.That(r.Expanded(1f).Contains(new Float2(2.5f, 0f)), Is.True);
        }
    }
}
