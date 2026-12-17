using LastStand.Core.Combat;
using LastStand.Core.Enemies;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>
    /// Adapter around Core <see cref="EnemyBrain"/> + <see cref="Health"/>. Pooled; the EnemyManager
    /// ticks it (no per-enemy Update) so the alive list is one tight loop.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class EnemyAgent : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        private Rigidbody2D _rb;
        private EnemyDefinition _definition;
        private Vector2 _knockback;
        private Vector2 _waypoint;
        private bool _hasWaypoint;
        private float _flashTimer;

        /// <summary>Stable id for Core trackers (StallMonitor).</summary>
        public int StableId { get; private set; }
        public EnemyData Data { get; private set; }
        public EnemyBrain Brain { get; private set; }
        public Health Health { get; private set; }
        public Rigidbody2D Body => _rb;
        public bool IsAlive => Brain != null && Brain.State != EnemyState.Dormant && Brain.State != EnemyState.Dead;
        /// <summary>Index in the manager's alive list (for O(1) removal); -1 when pooled.</summary>
        internal int AliveIndex { get; set; } = -1;

        /// <summary>Called once when the pool creates this instance.</summary>
        public void Setup(EnemyData data)
        {
            Data = data;
            StableId = GetInstanceID();
            _definition = data.ToDefinition();
            Brain = new EnemyBrain(_definition);
            Health = new Health(_definition.MaxHealth);
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.linearDamping = 0f;
            _rb.mass = 1f;
            GetComponent<CircleCollider2D>().radius = 0.5f;
            transform.localScale = Vector3.one * (data.radius * 2f);
            gameObject.layer = Layers.Enemy;
            if (body != null) body.color = data.color;
        }

        public void Spawn(Vector2 position, Vector2 waypoint, bool hasWaypoint)
        {
            transform.position = position;
            _rb.position = position;
            _rb.linearVelocity = Vector2.zero;
            Health.Reset();
            Brain.Activate(_definition);
            _knockback = Vector2.zero;
            _flashTimer = 0f;
            _waypoint = waypoint;
            _hasWaypoint = hasWaypoint;
            if (body != null) body.color = Data.color;
        }

        /// <summary>Anti-stall reset: back to a spawn point, same type and current health, chasing again.</summary>
        public void ResetTo(Vector2 position, Vector2 waypoint, bool hasWaypoint)
        {
            transform.position = position;
            _rb.position = position;
            _rb.linearVelocity = Vector2.zero;
            Brain.Activate(_definition);
            _knockback = Vector2.zero;
            _waypoint = waypoint;
            _hasWaypoint = hasWaypoint;
        }

        /// <returns>True when an attack lands on the player this step.</returns>
        public bool Simulate(float dt, Vector2 playerPosition, bool playerAlive, Rect room, FeelData feel)
        {
            Vector2 pos = _rb.position;
            if (_hasWaypoint && room.Contains(pos)) _hasWaypoint = false;
            Vector2 target = _hasWaypoint ? _waypoint : playerPosition;
            bool attack = Brain.Tick(pos.ToFloat2(), target.ToFloat2(), playerAlive, dt);
            if (_hasWaypoint) attack = false; // never "attack" a doorway

            if (_knockback.sqrMagnitude > 0.0001f)
                _knockback *= Mathf.Exp(-feel.knockbackDecayPerSecond * dt);
            else
                _knockback = Vector2.zero;

            _rb.linearVelocity = Brain.DesiredVelocity.ToVector2() + _knockback;
            return attack;
        }

        /// <returns>True if this hit killed the enemy.</returns>
        public bool TakeHit(float damage, string weaponId, Vector2 direction, float knockback, FeelData feel)
        {
            if (!IsAlive) return false;
            Health.TakeDamage(new DamageInfo(damage, weaponId));
            _knockback += direction * (knockback * feel.knockbackScale * (1f - _definition.KnockbackResistance));
            if (_knockback.sqrMagnitude > feel.maxKnockbackSpeed * feel.maxKnockbackSpeed)
                _knockback = _knockback.normalized * feel.maxKnockbackSpeed;
            _flashTimer = feel.enemyHitFlashDuration;
            return Health.IsDead;
        }

        public void UpdateVisuals(float dt)
        {
            if (body == null) return;
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                body.color = Color.white;
                return;
            }
            body.color = Brain.State == EnemyState.WindingUp ? Data.telegraphColor : Data.color;
        }
    }
}
