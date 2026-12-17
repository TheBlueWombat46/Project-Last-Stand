using LastStand.Core.Movement;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>Player movement and health (P3, AC-M1-02).</summary>
    [CreateAssetMenu(menuName = "Last Stand/Player Data", fileName = "PlayerData")]
    public sealed class PlayerData : ScriptableObject
    {
        [Header("Movement")]
        [Min(0f)] public float walkSpeed = 4.5f;
        [Tooltip("Off after playtest 1: walking already outpaces enemies. May return later as a weaker upgrade.")]
        public bool sprintEnabled;
        [Min(1f)] public float sprintMultiplier = 1.6f;
        [Min(0f)] public float acceleration = 40f;
        [Min(0f)] public float deceleration = 50f;
        public bool useStamina;
        [Min(0f)] public float staminaMax = 3f;
        [Min(0f)] public float staminaRegenPerSecond = 1f;
        [Min(0f)] public float staminaRegenDelay = 0.5f;

        [Header("Health")]
        [Min(1f)] public float maxHealth = 100f;
        [Min(0f)] public float invulnerability = 0.4f;

        [Header("Body")]
        [Min(0.05f)] public float colliderRadius = 0.35f;
        [Tooltip("Heavier than enemies so a crowd shoves less.")]
        [Min(0.1f)] public float mass = 3f;

        public MovementSettings ToMovementSettings() => new MovementSettings
        {
            WalkSpeed = walkSpeed,
            SprintEnabled = sprintEnabled,
            SprintMultiplier = sprintMultiplier,
            Acceleration = acceleration,
            Deceleration = deceleration,
            UseStamina = useStamina,
            StaminaMax = staminaMax,
            StaminaRegenPerSecond = staminaRegenPerSecond,
            StaminaRegenDelay = staminaRegenDelay,
        };

        public void CopyFrom(MovementSettings m)
        {
            walkSpeed = m.WalkSpeed;
            sprintEnabled = m.SprintEnabled;
            sprintMultiplier = m.SprintMultiplier;
            acceleration = m.Acceleration;
            deceleration = m.Deceleration;
            useStamina = m.UseStamina;
            staminaMax = m.StaminaMax;
            staminaRegenPerSecond = m.StaminaRegenPerSecond;
            staminaRegenDelay = m.StaminaRegenDelay;
        }
    }
}
