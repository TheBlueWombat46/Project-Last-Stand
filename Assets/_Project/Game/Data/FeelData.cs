using UnityEngine;

namespace LastStand.Game
{
    /// <summary>Game-feel numbers: shake, hit-stop, flashes, knockback, tracers, optional audio (P3).</summary>
    [CreateAssetMenu(menuName = "Last Stand/Feel Data", fileName = "FeelData")]
    public sealed class FeelData : ScriptableObject
    {
        [Header("Screen shake (trauma 0-1; offset = max * trauma^2)")]
        [Min(0f)] public float maxShakeOffset = 0.3f;
        [Min(0f)] public float shakeDecayPerSecond = 2.5f;
        [Range(0f, 1f)] public float playerHitShake = 0.45f;

        [Header("Hit-stop")]
        [Tooltip("Real-time seconds the game freezes on a kill. 0 = off.")]
        [Min(0f)] public float hitStopOnKill = 0.025f;

        [Header("Flashes")]
        [Min(0f)] public float muzzleFlashDuration = 0.05f;
        [Min(0f)] public float enemyHitFlashDuration = 0.07f;

        [Header("Knockback")]
        [Tooltip("Multiplies each weapon's Knockback (units/second added per hit).")]
        [Min(0f)] public float knockbackScale = 1f;
        [Min(0f)] public float knockbackDecayPerSecond = 12f;
        [Min(0f)] public float maxKnockbackSpeed = 10f;

        [Header("Tracers")]
        [Min(0f)] public float tracerDuration = 0.05f;
        [Min(0.001f)] public float tracerWidth = 0.05f;

        [Header("Audio (optional placeholders)")]
        public AudioClip fireClip;
        public AudioClip enemyHitClip;
        public AudioClip enemyKillClip;
        public AudioClip playerHurtClip;
    }
}
