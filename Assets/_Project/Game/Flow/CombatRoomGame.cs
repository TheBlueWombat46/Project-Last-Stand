using System;
using System.IO;
using LastStand.Core.Combat;
using LastStand.Core.Random;
using LastStand.Core.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastStand.Game
{
    /// <summary>
    /// Root of the M1 combat room: owns the RunSession, wires the adapters, handles player damage,
    /// death, run-log writing and restart. Also the API the dev tools call.
    /// </summary>
    public sealed class CombatRoomGame : MonoBehaviour
    {
        /// <summary>Raised when a combat room starts (the dev tools attach themselves here).</summary>
        public static event Action<CombatRoomGame> Started;

        [Header("Data")]
        [SerializeField] private PlayerData playerData;
        [SerializeField] private FeelData feelData;
        [SerializeField] private SpawnData spawnData;
        [Tooltip("Pistol (secondary) first so it is held at the start; primaries fill slots 1 and 2 in order.")]
        [SerializeField] private WeaponData[] startingWeapons = Array.Empty<WeaponData>();
        [SerializeField] private EnemyManager.PoolEntry[] enemyPools = Array.Empty<EnemyManager.PoolEntry>();
        [SerializeField] private InputActionAsset controls;

        [Header("Scene")]
        [SerializeField] private PlayerController player;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private EnemyManager enemies;
        [SerializeField] private TracerPool tracers;
        [SerializeField] private Hud hud;
        [SerializeField] private AudioSource sfx;
        [SerializeField] private SpawnPoint[] spawnPoints = Array.Empty<SpawnPoint>();
        [Tooltip("Room interior in world units. Enemies use the doorway entry until inside it.")]
        [SerializeField] private Rect roomBounds = new Rect(-12f, -7f, 24f, 14f);

        private InputAction _restart;

        public RunSession Session { get; private set; }
        public Rng WeaponRng { get; private set; }
        public PlayerController Player => player;
        public EnemyManager Enemies => enemies;
        public TracerPool Tracers => tracers;
        public CameraFollow CameraFollow => cameraFollow;
        public InputActionAsset Controls => controls;
        public FeelData Feel => feelData;
        public string LastRunLogPath { get; private set; }

        private void Awake()
        {
            GameTime.Reset();
            Session = new RunSession(RunSession.NewSeed(), BuildInfo.Id);
            WeaponRng = Session.Rng.Get(RngStream.Weapons);

            controls.Enable();
            _restart = controls.FindAction("Gameplay/Restart", true);

            Camera cam = cameraFollow.GetComponent<Camera>();
            player.Init(this, playerData, feelData, startingWeapons, controls, cam);
            cameraFollow.Init(player.transform, feelData);
            tracers.Init(feelData);
            enemies.Init(this, enemyPools, spawnData, feelData, spawnPoints, roomBounds);
            hud.Init(this);
        }

        private void Start()
        {
            Started?.Invoke(this);
        }

        private void Update()
        {
            GameTime.Tick(Time.unscaledDeltaTime);
            if (!Session.IsOver)
            {
                Session.Tick(Time.deltaTime);
            }
            else if (_restart.WasPressedThisFrame())
            {
                Restart();
            }
        }

        /// <summary>An enemy attack landed (EnemyBrain resolved a hit in range).</summary>
        public void DamagePlayer(EnemyAgent attacker)
        {
            if (Session.IsOver || player.GodMode) return;
            Health health = player.Health;
            float applied = health.TakeDamage(new DamageInfo(attacker.Data.attackDamage, null, attacker.GetInstanceID()));
            if (applied <= 0f) return;
            Session.Log.Add(Session.Time, RunEventType.PlayerDamaged, attacker.Data.id, null, applied);
            cameraFollow.AddTrauma(feelData.playerHitShake);
            PlaySfx(feelData.playerHurtClip);
            if (health.IsDead) EndRun(RunOutcome.Died, attacker.Data.id);
        }

        private void EndRun(RunOutcome outcome, string cause)
        {
            if (Session.IsOver) return;
            Session.End(outcome, cause);
            player.Motor.Frozen = true;
            WriteRunLog();
        }

        private void WriteRunLog()
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "runlogs");
                Directory.CreateDirectory(dir);
                string file = $"run-{DateTime.Now:yyyyMMdd-HHmmss}-{Session.Seed}.json";
                LastRunLogPath = Path.Combine(dir, file);
                File.WriteAllText(LastRunLogPath, Session.Log.ToJson());
                Debug.Log($"[RunLog] Wrote {LastRunLogPath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RunLog] Could not write run log: {e.Message}");
            }
        }

        private void OnApplicationQuit()
        {
            if (Session != null && !Session.IsOver) EndRun(RunOutcome.Quit, null);
        }

        public void Restart()
        {
            GameTime.Reset();
            SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
        }

        public void PlaySfx(AudioClip clip)
        {
            if (clip != null && sfx != null) sfx.PlayOneShot(clip);
        }

        // ---- Dev tools API (used by LastStand.Debug, editor and development builds only) ----

        public void SpawnEnemies(string enemyId, int count)
        {
            for (int i = 0; i < count; i++) enemies.SpawnAtPoint(enemyId);
        }

        public void RefillAmmo() => player.Loadout.RefillAll();

        public void KillAllEnemies() => enemies.KillAll("debug");
    }
}
