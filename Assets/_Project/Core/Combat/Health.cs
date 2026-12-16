using System;

namespace LastStand.Core.Combat
{
    /// <summary>What hit something. Same shape for the player and enemies (ARCHITECTURE §7).</summary>
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly string WeaponId;   // null for enemy attacks
        public readonly int SourceId;      // adapter-defined id of the attacker; 0 = unknown

        public DamageInfo(float amount, string weaponId = null, int sourceId = 0)
        {
            Amount = amount;
            WeaponId = weaponId;
            SourceId = sourceId;
        }
    }

    /// <summary>
    /// Hit points with an optional invulnerability window after each hit (used for the player
    /// so a crowd cannot delete them in one frame; enemies use 0).
    /// </summary>
    public sealed class Health
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public float InvulnerabilityDuration { get; }
        public bool IsDead => Current <= 0f;
        public bool IsInvulnerable => _invulnRemaining > 0f;
        public float Fraction => Max > 0f ? Current / Max : 0f;

        /// <summary>Raised once per hit that changed health: (info, amountApplied).</summary>
        public event Action<DamageInfo, float> Damaged;
        /// <summary>Raised once, on the hit that brought health to zero.</summary>
        public event Action<DamageInfo> Died;

        private float _invulnRemaining;

        public Health(float max, float invulnerabilityDuration = 0f)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException(nameof(max));
            Max = max;
            Current = max;
            InvulnerabilityDuration = invulnerabilityDuration;
        }

        public void Tick(float dt)
        {
            if (_invulnRemaining > 0f) _invulnRemaining = MathF.Max(0f, _invulnRemaining - dt);
        }

        /// <returns>The amount of health actually removed.</returns>
        public float TakeDamage(DamageInfo info)
        {
            if (IsDead || IsInvulnerable || info.Amount <= 0f) return 0f;
            float applied = MathF.Min(info.Amount, Current);
            Current -= applied;
            if (InvulnerabilityDuration > 0f) _invulnRemaining = InvulnerabilityDuration;
            Damaged?.Invoke(info, applied);
            if (IsDead) Died?.Invoke(info);
            return applied;
        }

        /// <returns>The amount actually healed.</returns>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f) return 0f;
            float applied = MathF.Min(amount, Max - Current);
            Current += applied;
            return applied;
        }

        /// <summary>Resets to full health, e.g. when a pooled enemy is reused or the run restarts.</summary>
        public void Reset(float? newMax = null)
        {
            if (newMax.HasValue)
            {
                if (newMax.Value <= 0f) throw new ArgumentOutOfRangeException(nameof(newMax));
                Max = newMax.Value;
            }
            Current = Max;
            _invulnRemaining = 0f;
        }

        /// <summary>Sets health directly (recycled enemies keep their health, ARCHITECTURE §9.4).</summary>
        public void SetCurrent(float value)
        {
            Current = MathF.Max(0f, MathF.Min(Max, value));
        }
    }
}
