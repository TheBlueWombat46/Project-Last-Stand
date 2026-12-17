using LastStand.Core.Combat;
using LastStand.Core.Enemies;
using LastStand.Core.Movement;
using LastStand.Core.Spawning;

namespace LastStand.Core.Content
{
    /// <summary>
    /// Starting numbers for the M1 combat experiment (X-1). These are first guesses to tune in playtests,
    /// not balanced values. Unity data assets are generated from these once, then tuned in the editor;
    /// after that the assets are the source of truth and this class only feeds tests.
    /// </summary>
    public static class PrototypeContent
    {
        public static WeaponDefinition Pistol() => new WeaponDefinition("pistol", "Pistol", WeaponSlotType.Secondary, new WeaponStats
        {
            Damage = 12f, FireRate = 4f, MagazineSize = 12, UnlimitedReserve = true, ReloadTime = 1.1f,
            SpreadDegrees = 3f, Pellets = 1, Range = 18f, Knockback = 0.6f, FireMode = FireMode.SemiAuto,
        });

        public static WeaponDefinition Rifle() => new WeaponDefinition("rifle", "Assault Rifle", WeaponSlotType.Primary, new WeaponStats
        {
            Damage = 14f, FireRate = 9f, MagazineSize = 30, ReserveMax = 150, ReloadTime = 1.8f,
            SpreadDegrees = 5f, Pellets = 1, Range = 22f, Knockback = 0.8f, FireMode = FireMode.Automatic,
        });

        public static WeaponDefinition Shotgun() => new WeaponDefinition("shotgun", "Shotgun", WeaponSlotType.Primary, new WeaponStats
        {
            Damage = 9f, FireRate = 1.2f, MagazineSize = 6, ReserveMax = 36, ReloadTime = 2.2f,
            SpreadDegrees = 28f, Pellets = 8, Range = 9f, Knockback = 3f, FireMode = FireMode.SemiAuto,
        });

        public static EnemyDefinition Walker() => new EnemyDefinition
        {
            Id = "walker", MaxHealth = 24f, MoveSpeed = 1.4f, AttackDamage = 12f, AttackRange = 0.9f,
            AttackWindup = 0.4f, AttackCooldown = 1.1f, KnockbackResistance = 0f,
        };

        public static EnemyDefinition Runner() => new EnemyDefinition
        {
            Id = "runner", MaxHealth = 12f, MoveSpeed = 3.4f, AttackDamage = 8f, AttackRange = 0.8f,
            AttackWindup = 0.25f, AttackCooldown = 0.8f, KnockbackResistance = 0f,
        };

        public static MovementSettings PlayerMovement() => new MovementSettings();

        public static SpawnTable SpawnTable() => new SpawnTable(new[]
        {
            new SpawnTableEntry { EnemyId = "walker", Weight = 4f, AvailableAfter = 0f },
            new SpawnTableEntry { EnemyId = "runner", Weight = 1f, AvailableAfter = 45f },
        });

        public const float PlayerMaxHealth = 100f;
        public const float PlayerInvulnerability = 0.4f;
    }
}
