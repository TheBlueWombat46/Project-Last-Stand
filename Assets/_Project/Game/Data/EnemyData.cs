using LastStand.Core.Enemies;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>Authored enemy archetype (P3, AC-M1-02).</summary>
    [CreateAssetMenu(menuName = "Last Stand/Enemy Data", fileName = "EnemyData")]
    public sealed class EnemyData : ScriptableObject
    {
        public string id = "walker";

        [Header("Stats")]
        [Min(1f)] public float maxHealth = 30f;
        [Min(0f)] public float moveSpeed = 1.6f;
        [Min(0f)] public float attackDamage = 10f;
        [Min(0.05f)] public float attackRange = 0.9f;
        [Min(0f)] public float attackWindup = 0.35f;
        [Min(0f)] public float attackCooldown = 1f;
        [Range(0f, 1f)] public float knockbackResistance;

        [Header("Presentation (placeholder)")]
        [Min(0.05f)] public float radius = 0.3f;
        public Color color = new Color(0.45f, 0.75f, 0.35f, 1f);
        public Color telegraphColor = new Color(1f, 0.45f, 0.15f, 1f);

        [Header("Pooling")]
        [Min(0)] public int poolPrewarm = 32;

        public EnemyDefinition ToDefinition()
        {
            var d = new EnemyDefinition
            {
                Id = id,
                MaxHealth = maxHealth,
                MoveSpeed = moveSpeed,
                AttackDamage = attackDamage,
                AttackRange = attackRange,
                AttackWindup = attackWindup,
                AttackCooldown = attackCooldown,
                KnockbackResistance = knockbackResistance,
            };
            d.Validate();
            return d;
        }

        public void CopyFrom(EnemyDefinition d)
        {
            id = d.Id;
            maxHealth = d.MaxHealth;
            moveSpeed = d.MoveSpeed;
            attackDamage = d.AttackDamage;
            attackRange = d.AttackRange;
            attackWindup = d.AttackWindup;
            attackCooldown = d.AttackCooldown;
            knockbackResistance = d.KnockbackResistance;
        }
    }
}
