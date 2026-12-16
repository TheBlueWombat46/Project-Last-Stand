using LastStand.Core.Combat;
using LastStand.Core.Content;
using LastStand.Core.Math;
using LastStand.Core.Random;
using NUnit.Framework;

namespace LastStand.Core.Tests
{
    // AC-M1-03: slot switching.
    public class LoadoutTests
    {
        private readonly Float2[] _dirs = new Float2[16];
        private readonly Rng _rng = new Rng(1);

        private static Loadout Full(float switchTime = 0.25f)
        {
            var l = new Loadout(switchTime);
            l.Equip(LoadoutSlots.Secondary, PrototypeContent.Pistol());
            l.Equip(LoadoutSlots.Primary1, PrototypeContent.Rifle());
            l.Equip(LoadoutSlots.Primary2, PrototypeContent.Shotgun());
            return l;
        }

        [Test]
        public void FirstEquippedWeaponBecomesActive()
        {
            var l = Full();
            Assert.That(l.ActiveSlot, Is.EqualTo(LoadoutSlots.Secondary));
            Assert.That(l.Active.Definition.Id, Is.EqualTo("pistol"));
        }

        [Test]
        public void PrimaryCannotGoInSecondarySlotAndViceVersa()
        {
            var l = new Loadout();
            Assert.Throws<System.ArgumentException>(() => l.Equip(LoadoutSlots.Secondary, PrototypeContent.Rifle()));
            Assert.Throws<System.ArgumentException>(() => l.Equip(LoadoutSlots.Primary1, PrototypeContent.Pistol()));
        }

        [Test]
        public void SwitchingTakesSwitchDurationBeforeFiring()
        {
            var l = Full(0.25f);
            Assert.That(l.SwitchTo(LoadoutSlots.Primary1), Is.True);
            Assert.That(l.TryFire(true, true, Float2.Right, _rng, _dirs, out _), Is.EqualTo(FireResult.Switching));
            l.Tick(0.26f);
            Assert.That(l.TryFire(true, true, Float2.Right, _rng, _dirs, out _), Is.EqualTo(FireResult.Fired));
        }

        [Test]
        public void SwitchingCancelsReloadAndKeepsAmmo()
        {
            var l = Full(0f);
            l.SwitchTo(LoadoutSlots.Primary2);
            l.TryFire(true, true, Float2.Right, _rng, _dirs, out _);
            Assert.That(l.TryReload(), Is.True);
            l.Tick(1f);
            l.SwitchTo(LoadoutSlots.Secondary);
            var shotgun = l.Get(LoadoutSlots.Primary2);
            Assert.That(shotgun.IsReloading, Is.False);
            Assert.That(shotgun.AmmoInMagazine, Is.EqualTo(5));
            Assert.That(shotgun.Reserve, Is.EqualTo(36));
        }

        [Test]
        public void HolsteredWeaponsDoNotReloadInBackground()
        {
            var l = Full(0f);
            l.SwitchTo(LoadoutSlots.Primary1);
            l.TryFire(true, true, Float2.Right, _rng, _dirs, out _);
            l.SwitchTo(LoadoutSlots.Secondary);
            l.Tick(10f);
            Assert.That(l.Get(LoadoutSlots.Primary1).AmmoInMagazine, Is.EqualTo(29));
        }

        [Test]
        public void SwitchToSameOrEmptySlotDoesNothing()
        {
            var l = new Loadout();
            l.Equip(LoadoutSlots.Secondary, PrototypeContent.Pistol());
            Assert.That(l.SwitchTo(LoadoutSlots.Secondary), Is.False);
            Assert.That(l.SwitchTo(LoadoutSlots.Primary1), Is.False);
            Assert.That(l.SwitchTo(7), Is.False);
            Assert.That(l.IsSwitching, Is.False);
        }

        [Test]
        public void CycleSkipsEmptySlotsAndWraps()
        {
            var l = new Loadout(0f);
            l.Equip(LoadoutSlots.Secondary, PrototypeContent.Pistol());
            l.Equip(LoadoutSlots.Primary1, PrototypeContent.Rifle());
            Assert.That(l.Cycle(1), Is.True);
            Assert.That(l.ActiveSlot, Is.EqualTo(LoadoutSlots.Primary1));
            Assert.That(l.Cycle(1), Is.True);
            Assert.That(l.ActiveSlot, Is.EqualTo(LoadoutSlots.Secondary));
            Assert.That(l.Cycle(-1), Is.True);
            Assert.That(l.ActiveSlot, Is.EqualTo(LoadoutSlots.Primary1));
        }

        [Test]
        public void ReplacingAWeaponReturnsTheOldOneWithFreshAmmo()
        {
            var l = Full(0f);
            l.SwitchTo(LoadoutSlots.Primary1);
            l.TryFire(true, true, Float2.Right, _rng, _dirs, out _);
            var old = l.Equip(LoadoutSlots.Primary1, PrototypeContent.Shotgun());
            Assert.That(old.Definition.Id, Is.EqualTo("rifle"));
            Assert.That(l.Active.Definition.Id, Is.EqualTo("shotgun"));
            Assert.That(l.Active.AmmoInMagazine, Is.EqualTo(6));
        }

        [Test]
        public void CannotReloadDuringSwitch()
        {
            var l = Full(0.25f);
            l.Tick(1f);
            l.TryFire(true, true, Float2.Right, _rng, _dirs, out _);
            l.SwitchTo(LoadoutSlots.Primary1);
            l.SwitchTo(LoadoutSlots.Secondary);
            Assert.That(l.TryReload(), Is.False);
            l.Tick(0.3f);
            Assert.That(l.TryReload(), Is.True);
        }

        [Test]
        public void SwitchedEventReportsFromAndTo()
        {
            var l = Full(0f);
            int from = -2, to = -2;
            l.Switched += (f, t) => { from = f; to = t; };
            l.SwitchTo(LoadoutSlots.Primary2);
            Assert.That(from, Is.EqualTo(LoadoutSlots.Secondary));
            Assert.That(to, Is.EqualTo(LoadoutSlots.Primary2));
        }
    }
}
