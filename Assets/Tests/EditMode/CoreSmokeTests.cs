using LastStand.Core.Combat;
using LastStand.Core.Content;
using LastStand.Core.Math;
using LastStand.Core.Random;
using NUnit.Framework;

namespace LastStand.Tests.EditMode
{
    /// <summary>Proves LastStand.Core compiles and runs inside the Unity editor (M1 setup).</summary>
    public class CoreSmokeTests
    {
        [Test]
        public void LoadoutWithPrototypeWeapons_FiresOnce()
        {
            var loadout = new Loadout();
            loadout.Equip(LoadoutSlots.Primary1, PrototypeContent.Rifle());
            loadout.Equip(LoadoutSlots.Secondary, PrototypeContent.Pistol());

            var pellets = new Float2[8];
            FireResult result = loadout.TryFire(true, true, Float2.Right, new Rng(12345UL), pellets, out int pelletCount);

            Assert.AreEqual(FireResult.Fired, result);
            Assert.AreEqual(1, pelletCount);
            Assert.AreEqual(LoadoutSlots.Primary1, loadout.ActiveSlot);
            Assert.AreEqual(29, loadout.Active.AmmoInMagazine);
            Assert.AreEqual(1f, pellets[0].Magnitude, 1e-4f);
        }
    }
}
