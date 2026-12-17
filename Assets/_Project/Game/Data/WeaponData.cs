using LastStand.Core.Combat;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>
    /// Authored weapon (P3, AC-M1-02). Field names match <see cref="WeaponStats"/> so the
    /// EditMode test can check that every Core stat is carried over.
    /// </summary>
    [CreateAssetMenu(menuName = "Last Stand/Weapon Data", fileName = "WeaponData")]
    public sealed class WeaponData : ScriptableObject
    {
        public string id = "weapon";
        public string displayName = "Weapon";
        public WeaponSlotType slotType = WeaponSlotType.Primary;

        [Header("Stats")]
        [Min(0f)] public float damage = 10f;
        [Min(0.01f)] public float fireRate = 4f;
        [Min(1)] public int magazineSize = 12;
        [Min(0)] public int reserveMax;
        public bool unlimitedReserve;
        [Min(0f)] public float reloadTime = 1.2f;
        [Range(0f, 360f)] public float spreadDegrees = 2f;
        [Min(1)] public int pellets = 1;
        [Min(0.1f)] public float range = 20f;
        [Min(0f)] public float knockback = 1f;
        public FireMode fireMode = FireMode.SemiAuto;

        [Header("Feel")]
        [Tooltip("Screen shake added per shot (trauma, 0-1).")]
        [Range(0f, 1f)] public float fireShake = 0.1f;
        public Color tracerColor = new Color(1f, 0.9f, 0.5f, 1f);

        public WeaponStats ToStats() => new WeaponStats
        {
            Damage = damage,
            FireRate = fireRate,
            MagazineSize = magazineSize,
            ReserveMax = reserveMax,
            UnlimitedReserve = unlimitedReserve,
            ReloadTime = reloadTime,
            SpreadDegrees = spreadDegrees,
            Pellets = pellets,
            Range = range,
            Knockback = knockback,
            FireMode = fireMode,
        };

        public WeaponDefinition ToDefinition() => new WeaponDefinition(id, displayName, slotType, ToStats());

        public void CopyFrom(WeaponDefinition definition)
        {
            id = definition.Id;
            displayName = definition.DisplayName;
            slotType = definition.SlotType;
            WeaponStats s = definition.Stats;
            damage = s.Damage;
            fireRate = s.FireRate;
            magazineSize = s.MagazineSize;
            reserveMax = s.ReserveMax;
            unlimitedReserve = s.UnlimitedReserve;
            reloadTime = s.ReloadTime;
            spreadDegrees = s.SpreadDegrees;
            pellets = s.Pellets;
            range = s.Range;
            knockback = s.Knockback;
            fireMode = s.FireMode;
        }
    }
}
