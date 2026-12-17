using System.Collections;
using LastStand.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStand.Tests.PlayMode
{
    /// <summary>AC-M1-01: the player can never pass through a wall, even sprinting straight or at an angle.</summary>
    public class PlayerWallCollisionTests
    {
        // Far from the origin so a scene left loaded by another test cannot get in the way.
        private static readonly Vector2 Origin = new Vector2(5000f, 5000f);
        private const float WallX = 3f;
        private const float WallThickness = 0.5f;
        private const float PushSeconds = 3f;

        private GameObject _wall;
        private GameObject _player;
        private PlayerData _data;

        [TearDown]
        public void TearDown()
        {
            if (_player != null) Object.Destroy(_player);
            if (_wall != null) Object.Destroy(_wall);
            if (_data != null) Object.Destroy(_data);
        }

        [UnityTest]
        public IEnumerator SprintingIntoWall_NeverEndsUpOnFarSide([Values(0f, 30f, -45f, 60f, 80f)] float angleDegrees)
        {
            _wall = new GameObject("Test Wall");
            _wall.layer = Layers.Wall;
            _wall.transform.position = (Vector3)(Origin + new Vector2(WallX, 0f));
            _wall.AddComponent<BoxCollider2D>().size = new Vector2(WallThickness, 400f);

            _data = ScriptableObject.CreateInstance<PlayerData>(); // prototype defaults: walk 4.5, sprint x1.6
            _data.sprintEnabled = true; // sprint is off in the game since playtest 1; the test still uses top speed
            _player = new GameObject("Test Player");
            _player.layer = Layers.Player;
            _player.transform.position = (Vector3)(Origin + new Vector2(1f, 0f));
            _player.AddComponent<Rigidbody2D>();
            _player.AddComponent<CircleCollider2D>();
            PlayerMotor motor = _player.AddComponent<PlayerMotor>();
            motor.Init(_data);

            float rad = angleDegrees * Mathf.Deg2Rad;
            motor.MoveInput = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            motor.SprintHeld = true;

            float nearFace = WallX - WallThickness * 0.5f;
            float maxX = float.MinValue;
            float elapsed = 0f;
            while (elapsed < PushSeconds)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
                float x = motor.Body.position.x - Origin.x;
                maxX = Mathf.Max(maxX, x);
                Assert.Less(x, nearFace, $"Player centre crossed the wall's near face at t={elapsed:0.00}s (angle {angleDegrees})");
            }

            Assert.IsTrue(motor.Movement.IsSprinting, "Player should have been sprinting");
            // It really reached the wall and pressed against it (radius 0.35 from the near face, small tolerance).
            Assert.Greater(maxX, nearFace - _data.colliderRadius - 0.1f, $"Player never reached the wall (max x {maxX:0.00})");
        }
    }
}
