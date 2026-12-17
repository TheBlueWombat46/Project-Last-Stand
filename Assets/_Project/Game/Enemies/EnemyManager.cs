using System;
using System.Collections.Generic;
using LastStand.Core.Math;
using LastStand.Core.Random;
using LastStand.Core.Run;
using LastStand.Core.Spawning;
using UnityEngine;
using UnityEngine.Pool;

namespace LastStand.Game
{
    /// <summary>
    /// Pools enemies per archetype, ticks the alive list and runs the M1 spawn timer
    /// (Core SpawnTimer + SpawnTable + SpawnPointPicker). No allocation in the per-frame loops.
    /// </summary>
    public sealed class EnemyManager : MonoBehaviour
    {
        [Serializable]
        public struct PoolEntry
        {
            public EnemyData data;
            public EnemyAgent prefab;
        }

        private sealed class Archetype
        {
            public EnemyData Data;
            public EnemyAgent Prefab;
            public ObjectPool<EnemyAgent> Pool;
        }

        private readonly Dictionary<string, Archetype> _archetypes = new Dictionary<string, Archetype>();
        private readonly List<EnemyAgent> _alive = new List<EnemyAgent>(256);
        private readonly List<Float2> _spawnPositions = new List<Float2>(8);
        private readonly List<int> _pickScratch = new List<int>(8);

        private CombatRoomGame _game;
        private SpawnData _spawnData;
        private FeelData _feel;
        private SpawnPoint[] _points;
        private SpawnTimer _timer;
        private SpawnTable _table;
        private Rng _rng;
        private Rect _room;

        public int AliveCount => _alive.Count;
        public bool SpawnerEnabled
        {
            get => _timer != null && _timer.Enabled;
            set { if (_timer != null) _timer.Enabled = value; }
        }
        public IReadOnlyList<EnemyAgent> Alive => _alive;

        public void Init(CombatRoomGame game, PoolEntry[] pools, SpawnData spawnData, FeelData feel, SpawnPoint[] points, Rect room)
        {
            _game = game;
            _spawnData = spawnData;
            _feel = feel;
            _points = points;
            _room = room;
            _rng = game.Session.Rng.Get(RngStream.Spawns);
            _timer = new SpawnTimer(spawnData.ToTimerSettings());
            _table = spawnData.ToTable();

            _spawnPositions.Clear();
            foreach (SpawnPoint p in points) _spawnPositions.Add(((Vector2)p.transform.position).ToFloat2());

            foreach (PoolEntry entry in pools)
            {
                if (entry.data == null || entry.prefab == null) continue;
                var a = new Archetype { Data = entry.data, Prefab = entry.prefab };
                a.Pool = new ObjectPool<EnemyAgent>(
                    () => Create(a),
                    e => e.gameObject.SetActive(true),
                    e => e.gameObject.SetActive(false),
                    e => { if (e != null) Destroy(e.gameObject); },
                    collectionCheck: false,
                    defaultCapacity: Mathf.Max(1, entry.data.poolPrewarm),
                    maxSize: 1024);
                _archetypes[entry.data.id] = a;
                Prewarm(a, entry.data.poolPrewarm);
            }
        }

        public IEnumerable<string> ArchetypeIds => _archetypes.Keys;

        private EnemyAgent Create(Archetype a)
        {
            EnemyAgent agent = Instantiate(a.Prefab, transform);
            agent.name = a.Data.id;
            agent.Setup(a.Data);
            agent.gameObject.SetActive(false);
            return agent;
        }

        private static void Prewarm(Archetype a, int count)
        {
            var temp = new EnemyAgent[count];
            for (int i = 0; i < count; i++) temp[i] = a.Pool.Get();
            for (int i = 0; i < count; i++) a.Pool.Release(temp[i]);
        }

        private void FixedUpdate()
        {
            if (_game == null) return;
            float dt = Time.fixedDeltaTime;
            RunSession session = _game.Session;
            PlayerController player = _game.Player;
            Vector2 playerPos = player.Position;
            bool playerAlive = !session.IsOver;

            if (playerAlive)
            {
                int toSpawn = _timer.Tick(dt, _alive.Count);
                for (int i = 0; i < toSpawn; i++)
                {
                    string id = _table.Pick(session.Time, _rng);
                    if (id != null) SpawnAtPoint(id);
                }
            }

            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyAgent e = _alive[i];
                if (e.Simulate(dt, playerPos, playerAlive, _room, _feel)) _game.DamagePlayer(e);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _alive.Count; i++) _alive[i].UpdateVisuals(dt);
        }

        /// <summary>Spawns at a point chosen by Core SpawnPointPicker (outside the view when possible).</summary>
        public EnemyAgent SpawnAtPoint(string enemyId)
        {
            if (_points.Length == 0) return null;
            Rect view = _game.CameraFollow.ViewRect;
            int index = SpawnPointPicker.Pick(_spawnPositions, _game.Player.Position.ToFloat2(), view.ToRect2(),
                _spawnData.viewMargin, _spawnData.minDistanceFromPlayer, _rng, _pickScratch);
            if (index < 0) return null;
            SpawnPoint point = _points[index];
            float j = _spawnData.jitter;
            Vector2 pos = (Vector2)point.transform.position + new Vector2(_rng.Range(-j, j), _rng.Range(-j, j));
            bool hasEntry = point.entry != null;
            return Spawn(enemyId, pos, hasEntry ? (Vector2)point.entry.position : pos, hasEntry);
        }

        public EnemyAgent Spawn(string enemyId, Vector2 position, Vector2 waypoint, bool hasWaypoint)
        {
            if (!_archetypes.TryGetValue(enemyId, out Archetype a)) return null;
            EnemyAgent agent = a.Pool.Get();
            agent.Spawn(position, waypoint, hasWaypoint);
            agent.AliveIndex = _alive.Count;
            _alive.Add(agent);
            _game.Session.Log.Add(_game.Session.Time, RunEventType.EnemySpawned, a.Data.id);
            return agent;
        }

        public void HitEnemy(EnemyAgent enemy, float damage, string weaponId, Vector2 direction, float knockback)
        {
            if (!enemy.IsAlive) return;
            RunEventLog log = _game.Session.Log;
            log.Add(_game.Session.Time, RunEventType.EnemyHit, weaponId, enemy.Data.id, damage);
            bool killed = enemy.TakeHit(damage, weaponId, direction, knockback, _feel);
            if (killed)
            {
                Kill(enemy, weaponId);
                GameTime.HitStop(_feel.hitStopOnKill);
                _game.PlaySfx(_feel.enemyKillClip);
            }
            else
            {
                _game.PlaySfx(_feel.enemyHitClip);
            }
        }

        public void Kill(EnemyAgent enemy, string weaponId)
        {
            if (enemy.AliveIndex < 0) return;
            enemy.Brain.Kill();
            _game.Session.Log.Add(_game.Session.Time, RunEventType.EnemyKilled, enemy.Data.id, weaponId);
            Remove(enemy);
            _archetypes[enemy.Data.id].Pool.Release(enemy);
        }

        public void KillAll(string cause)
        {
            for (int i = _alive.Count - 1; i >= 0; i--) Kill(_alive[i], cause);
        }

        private void Remove(EnemyAgent enemy)
        {
            int i = enemy.AliveIndex;
            int last = _alive.Count - 1;
            EnemyAgent moved = _alive[last];
            _alive[i] = moved;
            moved.AliveIndex = i;
            _alive.RemoveAt(last);
            enemy.AliveIndex = -1;
        }
    }
}
