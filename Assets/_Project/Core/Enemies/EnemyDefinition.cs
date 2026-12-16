using System;

namespace LastStand.Core.Enemies
{
    /// <summary>Plain-C# enemy archetype (ARCHITECTURE §9.1). Authored as an EnemyData asset in Unity.</summary>
    public sealed class EnemyDefinition
    {
        public string Id = "walker";
        public float MaxHealth = 30f;
        public float MoveSpeed = 1.6f;
        public float AttackDamage = 10f;
        public float AttackRange = 0.9f;     // centre-to-centre distance at which it can hit
        public float AttackWindup = 0.35f;   // telegraph before the hit lands
        public float AttackCooldown = 1.0f;
        public float KnockbackResistance;    // 0 = full knockback, 1 = immune

        public void Validate()
        {
            if (string.IsNullOrEmpty(Id)) throw new ArgumentException("Enemy id required");
            if (MaxHealth <= 0f) throw new ArgumentException($"{Id}: MaxHealth must be > 0");
            if (MoveSpeed < 0f) throw new ArgumentException($"{Id}: MoveSpeed must be >= 0");
            if (AttackRange <= 0f) throw new ArgumentException($"{Id}: AttackRange must be > 0");
            if (AttackWindup < 0f || AttackCooldown < 0f) throw new ArgumentException($"{Id}: timings must be >= 0");
            if (KnockbackResistance < 0f || KnockbackResistance > 1f) throw new ArgumentException($"{Id}: KnockbackResistance must be in [0,1]");
        }
    }
}
