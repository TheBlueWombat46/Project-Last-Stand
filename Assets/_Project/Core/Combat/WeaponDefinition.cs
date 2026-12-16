using System;

namespace LastStand.Core.Combat
{
    public enum WeaponSlotType
    {
        Primary,
        Secondary,
    }

    public enum FireMode
    {
        /// <summary>One shot per trigger press.</summary>
        SemiAuto,
        /// <summary>Fires repeatedly while the trigger is held.</summary>
        Automatic,
    }

    /// <summary>
    /// Plain-C# weapon stats. In Unity these come from a WeaponData ScriptableObject (P3, AC-M1-02),
    /// so tuning a number never needs a code change.
    /// </summary>
    public sealed class WeaponStats
    {
        public float Damage = 10f;            // per pellet
        public float FireRate = 4f;           // shots per second
        public int MagazineSize = 12;
        public int ReserveMax = 0;            // ignored when UnlimitedReserve
        public bool UnlimitedReserve;
        public float ReloadTime = 1.2f;       // seconds
        public float SpreadDegrees = 2f;      // full cone angle
        public int Pellets = 1;
        public float Range = 20f;             // world units
        public float Knockback = 1f;
        public FireMode FireMode = FireMode.SemiAuto;

        public float FireInterval => FireRate > 0f ? 1f / FireRate : float.PositiveInfinity;

        public void Validate(string id)
        {
            if (Damage < 0f) throw new ArgumentException($"{id}: Damage must be >= 0");
            if (FireRate <= 0f) throw new ArgumentException($"{id}: FireRate must be > 0");
            if (MagazineSize < 1) throw new ArgumentException($"{id}: MagazineSize must be >= 1");
            if (ReserveMax < 0) throw new ArgumentException($"{id}: ReserveMax must be >= 0");
            if (ReloadTime < 0f) throw new ArgumentException($"{id}: ReloadTime must be >= 0");
            if (SpreadDegrees < 0f || SpreadDegrees > 360f) throw new ArgumentException($"{id}: SpreadDegrees out of range");
            if (Pellets < 1) throw new ArgumentException($"{id}: Pellets must be >= 1");
            if (Range <= 0f) throw new ArgumentException($"{id}: Range must be > 0");
        }

        public WeaponStats Clone() => (WeaponStats)MemberwiseClone();
    }

    public sealed class WeaponDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public WeaponSlotType SlotType { get; }
        public WeaponStats Stats { get; }

        public WeaponDefinition(string id, string displayName, WeaponSlotType slotType, WeaponStats stats)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id required", nameof(id));
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            stats.Validate(id);
            Id = id;
            DisplayName = string.IsNullOrEmpty(displayName) ? id : displayName;
            SlotType = slotType;
            Stats = stats.Clone();
        }
    }
}
