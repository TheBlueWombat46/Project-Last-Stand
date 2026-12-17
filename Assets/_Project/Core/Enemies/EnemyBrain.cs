using System;
using LastStand.Core.Math;

namespace LastStand.Core.Enemies
{
    public enum EnemyState
    {
        Dormant,    // pooled, not in play
        Chasing,
        WindingUp,  // attack telegraph
        Recovering, // after an attack
        Dead,
    }

    /// <summary>
    /// M1 enemy behaviour: direct chase toward the player (no flow field yet, per ROADMAP M1),
    /// stop at attack range, telegraph, hit if the player is still in range, recover.
    /// The adapter moves the Rigidbody2D with <see cref="DesiredVelocity"/> and applies damage
    /// when <see cref="Tick"/> returns true.
    /// </summary>
    public sealed class EnemyBrain
    {
        public EnemyDefinition Definition { get; private set; }
        public EnemyState State { get; private set; } = EnemyState.Dormant;
        public Float2 DesiredVelocity { get; private set; }
        public float SpeedMultiplier { get; set; } = 1f;

        private float _timer;

        public EnemyBrain(EnemyDefinition definition)
        {
            Activate(definition);
            State = EnemyState.Dormant;
        }

        public void Activate(EnemyDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            State = EnemyState.Chasing;
            DesiredVelocity = Float2.Zero;
            _timer = 0f;
            SpeedMultiplier = 1f;
        }

        public void Kill()
        {
            State = EnemyState.Dead;
            DesiredVelocity = Float2.Zero;
        }

        public void Deactivate()
        {
            State = EnemyState.Dormant;
            DesiredVelocity = Float2.Zero;
        }

        /// <returns>True on the tick an attack lands on the player.</returns>
        public bool Tick(Float2 position, Float2 playerPosition, bool playerAlive, float dt)
        {
            if (State == EnemyState.Dormant || State == EnemyState.Dead) return false;

            Float2 toPlayer = playerPosition - position;
            float dist = toPlayer.Magnitude;
            bool inRange = dist <= Definition.AttackRange;

            switch (State)
            {
                case EnemyState.Chasing:
                    if (!playerAlive)
                    {
                        DesiredVelocity = Float2.Zero;
                        return false;
                    }
                    if (inRange)
                    {
                        State = EnemyState.WindingUp;
                        _timer = Definition.AttackWindup;
                        DesiredVelocity = Float2.Zero;
                        if (_timer <= 0f) return ResolveAttack(inRange);
                        return false;
                    }
                    DesiredVelocity = toPlayer.Normalized * (Definition.MoveSpeed * SpeedMultiplier);
                    return false;

                case EnemyState.WindingUp:
                    DesiredVelocity = Float2.Zero;
                    _timer -= dt;
                    if (_timer <= 0f) return ResolveAttack(inRange && playerAlive);
                    return false;

                case EnemyState.Recovering:
                    DesiredVelocity = Float2.Zero;
                    _timer -= dt;
                    if (_timer <= 0f) State = EnemyState.Chasing;
                    return false;
            }
            return false;
        }

        private bool ResolveAttack(bool hits)
        {
            State = EnemyState.Recovering;
            _timer = Definition.AttackCooldown;
            return hits;
        }
    }
}
