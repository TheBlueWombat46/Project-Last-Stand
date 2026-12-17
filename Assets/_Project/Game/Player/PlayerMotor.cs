using LastStand.Core.Movement;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>
    /// Thin adapter: Core <see cref="PlayerMovement"/> decides the velocity, Rigidbody2D handles walls (AC-M1-01).
    /// Input is set from outside (PlayerController, or a test).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerData data;

        private Rigidbody2D _body;
        private PlayerMovement _movement;

        public Vector2 MoveInput { get; set; }
        public bool SprintHeld { get; set; }
        public bool Frozen { get; set; }
        public Rigidbody2D Body => _body;
        public PlayerMovement Movement => _movement;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            if (data != null) Configure();
        }

        public void Init(PlayerData playerData)
        {
            data = playerData;
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            Configure();
        }

        private void Configure()
        {
            _movement = new PlayerMovement(data.ToMovementSettings());
            _body.bodyType = RigidbodyType2D.Dynamic;
            _body.gravityScale = 0f;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.freezeRotation = true;
            _body.mass = data.mass;
            _body.linearDamping = 0f;
            GetComponent<CircleCollider2D>().radius = data.colliderRadius;
        }

        private void FixedUpdate()
        {
            if (_movement == null) return;
            Vector2 input = Frozen ? Vector2.zero : MoveInput;
            // Start from what physics actually did last step (stopped by a wall, shoved by a crowd).
            _movement.SyncVelocity(_body.linearVelocity.ToFloat2());
            _body.linearVelocity = _movement.Step(input.ToFloat2(), SprintHeld && !Frozen, Time.fixedDeltaTime).ToVector2();
        }
    }
}
