using LastStand.Core.Combat;
using LastStand.Core.Content;
using LastStand.Core.Math;
using LastStand.Core.Random;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    // AC-M1-03: ammo, reload and slot switching behave per spec.
    public class WeaponStateTests
    {
        private readonly Float2[] _dirs = new Float2[16];
        private Rng _rng;

        [SetUp]
        public void SetUp() => _rng = new Rng(42);

        private static WeaponDefinition Make(FireMode mode = FireMode.SemiAuto, int mag = 3, int reserve = 5, bool unlimited = false,
            float reload = 1f, float rate = 10f, int pellets = 1, float spread = 0f)
        {
            return new WeaponDefinition("test", "Test", unlimited ? WeaponSlotType.Secondary : WeaponSlotType.Primary, new WeaponStats
            {
                MagazineSize = mag, ReserveMax = reserve, UnlimitedReserve = unlimited, ReloadTime = reload,
                FireRate = rate, Pellets = pellets, SpreadDegrees = spread, FireMode = mode,
            });
        }

        private FireResult Press(WeaponState w) => w.TryFire(true, true, Float2.Right, _rng, _dirs, out _);
        private FireResult Hold(WeaponState w) => w.TryFire(true, false, Float2.Right, _rng, _dirs, out _);

        [Test]
        public void StartsWithFullMagazineAndReserve()
        {
            var w = new WeaponState(Make(mag: 3, reserve: 5));
            Assert.That(w.AmmoInMagazine, Is.EqualTo(3));
            Assert.That(w.Reserve, Is.EqualTo(5));
        }

        [Test]
        public void FiringConsumesOneRoundPerShotRegardlessOfPellets()
        {
            var w = new WeaponState(Make(pellets: 8, spread: 30f));
            Assert.That(w.TryFire(true, true, Float2.Right, _rng, _dirs, out int pellets), Is.EqualTo(FireResult.Fired));
            Assert.That(pellets, Is.EqualTo(8));
            Assert.That(w.AmmoInMagazine, Is.EqualTo(2));
        }

        [Test]
        public void CooldownBlocksUntilFireIntervalPasses()
        {
            var w = new WeaponState(Make(rate: 4f)); // 0.25 s
            Assert.That(Press(w), Is.EqualTo(FireResult.Fired));
            w.Tick(0.2f);
            Assert.That(Press(w), Is.EqualTo(FireResult.Cooldown));
            w.Tick(0.06f);
            Assert.That(Press(w), Is.EqualTo(FireResult.Fired));
        }

        [Test]
        public void SemiAutoNeedsANewPress_AutomaticFiresWhileHeld()
        {
            var semi = new WeaponState(Make(FireMode.SemiAuto));
            Assert.That(Press(semi), Is.EqualTo(FireResult.Fired));
            semi.Tick(1f);
            Assert.That(Hold(semi), Is.EqualTo(FireResult.NotTriggered));

            var auto = new WeaponState(Make(FireMode.Automatic));
            Assert.That(Press(auto), Is.EqualTo(FireResult.Fired));
            auto.Tick(1f);
            Assert.That(Hold(auto), Is.EqualTo(FireResult.Fired));
        }

        [Test]
        public void NoTriggerMeansNoShot()
        {
            var w = new WeaponState(Make(FireMode.Automatic));
            Assert.That(w.TryFire(false, false, Float2.Right, _rng, _dirs, out _), Is.EqualTo(FireResult.NotTriggered));
            Assert.That(w.AmmoInMagazine, Is.EqualTo(3));
        }

        [Test]
        public void ReloadMovesRoundsFromReserveAfterReloadTime()
        {
            var w = new WeaponState(Make(mag: 3, reserve: 5, reload: 1f));
            Press(w); w.Tick(1f); Press(w); // 1 left
            Assert.That(w.TryStartReload(), Is.True);
            w.Tick(0.9f);
            Assert.That(w.IsReloading, Is.True);
            Assert.That(w.AmmoInMagazine, Is.EqualTo(1));
            w.Tick(0.11f);
            Assert.That(w.IsReloading, Is.False);
            Assert.That(w.AmmoInMagazine, Is.EqualTo(3));
            Assert.That(w.Reserve, Is.EqualTo(3));
        }

        [Test]
        public void ReloadTakesOnlyWhatReserveHas()
        {
            var w = new WeaponState(Make(mag: 3, reserve: 1, reload: 0.5f));
            for (int i = 0; i < 3; i++) { Press(w); w.Tick(0.2f); }
            Assert.That(w.AmmoInMagazine, Is.EqualTo(0));
            w.TryStartReload();
            w.Tick(0.5f);
            Assert.That(w.AmmoInMagazine, Is.EqualTo(1));
            Assert.That(w.Reserve, Is.EqualTo(0));
        }

        [Test]
        public void CannotReloadWhenFullOrReserveEmptyOrAlreadyReloading()
        {
            var full = new WeaponState(Make());
            Assert.That(full.TryStartReload(), Is.False);

            var w = new WeaponState(Make(mag: 3, reserve: 0));
            Press(w);
            Assert.That(w.TryStartReload(), Is.False);

            var r = new WeaponState(Make(mag: 3, reserve: 5));
            Press(r);
            Assert.That(r.TryStartReload(), Is.True);
            Assert.That(r.TryStartReload(), Is.False);
        }

        [Test]
        public void CannotFireWhileReloading()
        {
            var w = new WeaponState(Make());
            Press(w); w.Tick(1f);
            w.TryStartReload();
            Assert.That(Press(w), Is.EqualTo(FireResult.Reloading));
        }

        [Test]
        public void FiringOnEmptyMagazineStartsReload_DryFireWhenNoAmmoLeft()
        {
            var w = new WeaponState(Make(mag: 1, reserve: 1, reload: 0.5f));
            Press(w); w.Tick(1f);
            Assert.That(Press(w), Is.EqualTo(FireResult.EmptyStartedReload));
            w.Tick(0.5f);
            Assert.That(Press(w), Is.EqualTo(FireResult.Fired));
            w.Tick(1f);
            Assert.That(Press(w), Is.EqualTo(FireResult.Empty));
            Assert.That(w.IsCompletelyEmpty, Is.True);
        }

        [Test]
        public void UnlimitedReservePistolNeverRunsDry()
        {
            var pistol = new WeaponState(PrototypeContent.Pistol());
            int shots = 0;
            for (int i = 0; i < 2000 && shots < 200; i++)
            {
                if (pistol.TryFire(true, true, Float2.Right, _rng, _dirs, out _) == FireResult.Fired) shots++;
                pistol.Tick(0.3f);
            }
            Assert.That(shots, Is.EqualTo(200));
            Assert.That(pistol.IsCompletelyEmpty, Is.False);
            Assert.That(pistol.AddReserve(10), Is.EqualTo(0));
        }

        [Test]
        public void CancelReloadLosesProgressAndKeepsMagazine()
        {
            var w = new WeaponState(Make(reload: 1f));
            Press(w);
            w.TryStartReload();
            w.Tick(0.9f);
            w.CancelReload();
            Assert.That(w.IsReloading, Is.False);
            Assert.That(w.AmmoInMagazine, Is.EqualTo(2));
            w.TryStartReload();
            w.Tick(0.5f);
            Assert.That(w.IsReloading, Is.True);
        }

        [Test]
        public void AddReserveIsCappedAtReserveMax()
        {
            var w = new WeaponState(Make(reserve: 5));
            Assert.That(w.AddReserve(3), Is.EqualTo(0));
            w.RefillAll();
            Press(w); w.Tick(1f);
            w.TryStartReload(); w.Tick(2f); // reserve 4
            Assert.That(w.AddReserve(10), Is.EqualTo(1));
            Assert.That(w.Reserve, Is.EqualTo(5));
        }

        [Test]
        public void PelletsStayInsideSpreadCone()
        {
            var w = new WeaponState(Make(pellets: 8, spread: 30f));
            w.TryFire(true, true, new Float2(0f, 2f), _rng, _dirs, out int n);
            for (int i = 0; i < n; i++)
            {
                Assert.That(_dirs[i].Magnitude, Is.EqualTo(1f).Within(1e-4f));
                float cos = Float2.Dot(_dirs[i], Float2.Up);
                Assert.That(cos, Is.GreaterThanOrEqualTo(System.MathF.Cos(15f * System.MathF.PI / 180f) - 1e-4f));
            }
        }

        [Test]
        public void ZeroSpreadFiresStraight()
        {
            var w = new WeaponState(Make(spread: 0f));
            w.TryFire(true, true, new Float2(3f, 4f), _rng, _dirs, out _);
            Assert.That(_dirs[0].X, Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(_dirs[0].Y, Is.EqualTo(0.8f).Within(1e-5f));
        }

        [Test]
        public void StatsAreReadFromDefinitionData()
        {
            // AC-M1-02 core half: behaviour follows the data, with no code change.
            var stats = new WeaponStats { MagazineSize = 7, ReserveMax = 0, FireRate = 2f };
            var w = new WeaponState(new WeaponDefinition("x", null, WeaponSlotType.Primary, stats));
            Assert.That(w.AmmoInMagazine, Is.EqualTo(7));
            Press(w);
            Assert.That(w.CooldownRemaining, Is.EqualTo(0.5f).Within(1e-6f));
        }

        [Test]
        public void InvalidStatsAreRejected()
        {
            Assert.Throws<System.ArgumentException>(() =>
                new WeaponDefinition("bad", null, WeaponSlotType.Primary, new WeaponStats { MagazineSize = 0 }));
            Assert.Throws<System.ArgumentException>(() =>
                new WeaponDefinition("bad", null, WeaponSlotType.Primary, new WeaponStats { FireRate = 0f }));
            Assert.Throws<System.ArgumentException>(() =>
                new WeaponDefinition("bad", null, WeaponSlotType.Primary, new WeaponStats { Pellets = 0 }));
        }

        [Test]
        public void ThrowsWhenPelletBufferTooSmall()
        {
            var w = new WeaponState(Make(pellets: 4));
            Assert.Throws<System.ArgumentException>(() => w.TryFire(true, true, Float2.Right, _rng, new Float2[2], out _));
        }
    }
}
