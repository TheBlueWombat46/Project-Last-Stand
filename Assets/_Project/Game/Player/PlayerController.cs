using LastStand.Core.Combat;
using LastStand.Core.Math;
using LastStand.Core.Run;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastStand.Game
{
    /// <summary>
    /// Reads input, aims, and drives the Core <see cref="Loadout"/>. Shots are hitscan raycasts per pellet;
    /// walls stop them (AC-M1-03).
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform facing;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer muzzleFlash;
        [Tooltip("Shots start this far from the player's centre along the aim.")]
        [SerializeField] private float muzzleDistance = 0.55f;

        private readonly Float2[] _pellets = new Float2[64];
        private readonly WeaponData[] _slotData = new WeaponData[LoadoutSlots.Count];

        private CombatRoomGame _game;
        private PlayerMotor _motor;
        private FeelData _feel;
        private Camera _camera;
        private InputAction _move, _aim, _fire, _sprint, _reload, _weapon1, _weapon2, _weapon3, _cycle;
        private float _muzzleTimer;
        private Color _bodyColor;

        public Loadout Loadout { get; private set; }
        public Health Health { get; private set; }
        public bool GodMode { get; set; }
        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public Vector2 Position => _motor.Body.position;
        public PlayerMotor Motor => _motor;
        public WeaponData ActiveWeaponData => Loadout.ActiveSlot >= 0 ? _slotData[Loadout.ActiveSlot] : null;

        public void Init(CombatRoomGame game, PlayerData data, FeelData feel, WeaponData[] startingWeapons, InputActionAsset controls, Camera cam)
        {
            _game = game;
            _feel = feel;
            _camera = cam;
            _motor = GetComponent<PlayerMotor>();
            _motor.Init(data);
            Health = new Health(data.maxHealth, data.invulnerability);
            _bodyColor = bodyRenderer != null ? bodyRenderer.color : Color.white;
            if (muzzleFlash != null) muzzleFlash.enabled = false;

            Loadout = new Loadout();
            int nextPrimary = LoadoutSlots.Primary1;
            foreach (WeaponData w in startingWeapons)
            {
                if (w == null) continue;
                int slot = w.slotType == WeaponSlotType.Secondary ? LoadoutSlots.Secondary : nextPrimary++;
                if (slot > LoadoutSlots.Primary2 && slot != LoadoutSlots.Secondary) continue; // more than two primaries
                Loadout.Equip(slot, w.ToDefinition());
                _slotData[slot] = w;
            }
            Loadout.Switched += OnSwitched;

            InputActionMap map = controls.FindActionMap("Gameplay", true);
            _move = map.FindAction("Move", true);
            _aim = map.FindAction("Aim", true);
            _fire = map.FindAction("Fire", true);
            _sprint = map.FindAction("Sprint", true);
            _reload = map.FindAction("Reload", true);
            _weapon1 = map.FindAction("Weapon1", true);
            _weapon2 = map.FindAction("Weapon2", true);
            _weapon3 = map.FindAction("Weapon3", true);
            _cycle = map.FindAction("CycleWeapon", true);
        }

        private void OnSwitched(int from, int to)
        {
            WeaponState w = Loadout.Get(to);
            if (w != null) _game.Session.Log.Add(_game.Session.Time, RunEventType.WeaponSwitched, w.Definition.Id);
        }

        private void Update()
        {
            if (_game == null) return;
            float dt = Time.deltaTime;
            UpdateFlashes(dt);

            if (_game.Session.IsOver)
            {
                _motor.Frozen = true;
                return;
            }

            Health.Tick(dt);
            Loadout.Tick(dt);

            _motor.MoveInput = _move.ReadValue<Vector2>();
            _motor.SprintHeld = _sprint.IsPressed();

            UpdateAim();
            UpdateWeaponSelect();

            if (_reload.WasPressedThisFrame() && Loadout.TryReload()) LogReload();

            bool held = _fire.IsPressed();
            bool pressed = _fire.WasPressedThisFrame();
            if (held || pressed) TryFire(held, pressed);
        }

        private void UpdateAim()
        {
            Vector2 screen = _aim.ReadValue<Vector2>();
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
            Vector2 dir = (Vector2)world - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.0001f) AimDirection = dir.normalized;
            if (facing != null)
                facing.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg);
        }

        private void UpdateWeaponSelect()
        {
            if (_weapon1.WasPressedThisFrame()) Loadout.SwitchTo(LoadoutSlots.Primary1);
            else if (_weapon2.WasPressedThisFrame()) Loadout.SwitchTo(LoadoutSlots.Primary2);
            else if (_weapon3.WasPressedThisFrame()) Loadout.SwitchTo(LoadoutSlots.Secondary);
            else
            {
                float scroll = _cycle.ReadValue<float>();
                if (scroll > 0.01f) Loadout.Cycle(-1);
                else if (scroll < -0.01f) Loadout.Cycle(1);
            }
        }

        private void TryFire(bool held, bool pressed)
        {
            FireResult result = Loadout.TryFire(held, pressed, AimDirection.ToFloat2(), _game.WeaponRng, _pellets, out int count);
            switch (result)
            {
                case FireResult.Fired:
                    FirePellets(count);
                    break;
                case FireResult.EmptyStartedReload:
                    LogReload();
                    break;
                case FireResult.Empty:
                    if (pressed) _game.Session.Log.Add(_game.Session.Time, RunEventType.AmmoEmpty, Loadout.Active.Definition.Id);
                    break;
            }
        }

        private void FirePellets(int count)
        {
            WeaponState weapon = Loadout.Active;
            WeaponStats stats = weapon.Stats;
            string weaponId = weapon.Definition.Id;
            WeaponData data = ActiveWeaponData;
            Color tracerColor = data != null ? data.tracerColor : Color.yellow;
            Vector2 center = transform.position;

            _game.Session.Log.Add(_game.Session.Time, RunEventType.ShotFired, weaponId);

            for (int i = 0; i < count; i++)
            {
                Vector2 dir = _pellets[i].ToVector2();
                Vector2 origin = center + dir * muzzleDistance;
                float range = Mathf.Max(0f, stats.Range - muzzleDistance);
                RaycastHit2D hit = Physics2D.Raycast(origin, dir, range, Layers.ShotMask);
                Vector2 end = origin + dir * range;
                if (hit.collider != null)
                {
                    end = hit.point;
                    if (hit.collider.gameObject.layer == Layers.Enemy && hit.collider.TryGetComponent(out EnemyAgent enemy))
                        _game.Enemies.HitEnemy(enemy, stats.Damage, weaponId, dir, stats.Knockback);
                }
                _game.Tracers.Show(origin, end, tracerColor);
            }

            _muzzleTimer = _feel.muzzleFlashDuration;
            if (muzzleFlash != null) muzzleFlash.enabled = _muzzleTimer > 0f;
            if (data != null) _game.CameraFollow.AddTrauma(data.fireShake);
            _game.PlaySfx(_feel.fireClip);
        }

        private void LogReload()
        {
            _game.Session.Log.Add(_game.Session.Time, RunEventType.ReloadStarted, Loadout.Active.Definition.Id);
        }

        private void UpdateFlashes(float dt)
        {
            if (_muzzleTimer > 0f)
            {
                _muzzleTimer -= dt;
                if (_muzzleTimer <= 0f && muzzleFlash != null) muzzleFlash.enabled = false;
            }
            if (bodyRenderer != null)
            {
                bool blink = Health != null && Health.IsInvulnerable && !Health.IsDead && (Time.unscaledTime * 20f) % 2f < 1f;
                Color c = _bodyColor;
                if (Health != null && Health.IsDead) c = new Color(0.35f, 0.35f, 0.35f, 1f);
                c.a = blink ? 0.35f : 1f;
                bodyRenderer.color = c;
            }
        }
    }
}
