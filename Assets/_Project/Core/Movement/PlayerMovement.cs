using System;
using LastStand.Core.Math;

namespace LastStand.Core.Movement
{
    /// <summary>Tunable movement feel (data asset in Unity).</summary>
    public sealed class MovementSettings
    {
        public float WalkSpeed = 4.5f;          // units per second
        /// <summary>Off after playtest 1: walking already outpaces enemies. May return as a weaker upgrade.</summary>
        public bool SprintEnabled;
        public float SprintMultiplier = 1.6f;
        public float Acceleration = 40f;        // units per second^2
        public float Deceleration = 50f;
        /// <summary>Stamina is pending in the GDD (§9), so it is off by default.</summary>
        public bool UseStamina;
        public float StaminaMax = 3f;           // seconds of sprint
        public float StaminaRegenPerSecond = 1f;
        public float StaminaRegenDelay = 0.5f;
    }

    /// <summary>
    /// Velocity model for the player (REQ-CMB-01: walk and sprint). The Unity adapter feeds the result
    /// to Rigidbody2D.linearVelocity, so walls are handled by physics, not here.
    /// </summary>
    public sealed class PlayerMovement
    {
        public MovementSettings Settings { get; }
        public Float2 Velocity { get; private set; }
        public bool IsSprinting { get; private set; }
        public float Stamina { get; private set; }

        private float _regenDelayRemaining;

        public PlayerMovement(MovementSettings settings)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Stamina = settings.StaminaMax;
        }

        /// <param name="input">Raw move input; length above 1 is clamped (keyboard diagonals).</param>
        public Float2 Step(Float2 input, bool sprintHeld, float dt)
        {
            Float2 dir = input.ClampMagnitude(1f);
            bool moving = dir.SqrMagnitude > 1e-4f;

            bool canSprint = !Settings.UseStamina || Stamina > 0f;
            IsSprinting = Settings.SprintEnabled && sprintHeld && moving && canSprint;

            if (Settings.UseStamina)
            {
                if (IsSprinting)
                {
                    Stamina = MathF.Max(0f, Stamina - dt);
                    _regenDelayRemaining = Settings.StaminaRegenDelay;
                }
                else if (_regenDelayRemaining > 0f)
                {
                    _regenDelayRemaining -= dt;
                }
                else
                {
                    Stamina = MathF.Min(Settings.StaminaMax, Stamina + Settings.StaminaRegenPerSecond * dt);
                }
            }

            float speed = Settings.WalkSpeed * (IsSprinting ? Settings.SprintMultiplier : 1f);
            Float2 target = dir * speed;
            float rate = moving ? Settings.Acceleration : Settings.Deceleration;
            Velocity = Float2.MoveTowards(Velocity, target, rate * dt);
            return Velocity;
        }

        /// <summary>Lets the adapter apply what physics actually did (e.g. stopped by a wall).</summary>
        public void SyncVelocity(Float2 actual) => Velocity = actual;

        public void Reset()
        {
            Velocity = Float2.Zero;
            IsSprinting = false;
            Stamina = Settings.StaminaMax;
            _regenDelayRemaining = 0f;
        }
    }
}
