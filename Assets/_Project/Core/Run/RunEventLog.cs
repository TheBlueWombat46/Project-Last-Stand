using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LastStand.Core.Run
{
    public enum RunEventType
    {
        RunStarted,
        ShotFired,
        EnemyHit,
        EnemyKilled,
        EnemySpawned,
        PlayerDamaged,
        ReloadStarted,
        WeaponSwitched,
        AmmoEmpty,
        PlayerDied,
        RunEnded,
        Note,
        EnemyReset,      // anti-stall: moved back to a spawn point, no reward
        CombatEnded,     // value = round number
        CombatStarted,   // value = round number
        EnemiesCleared,  // phase end removed enemies with no reward; value = count
    }

    public struct RunEvent
    {
        public float Time;
        public RunEventType Type;
        public string Subject;   // weapon id, enemy id, or note text
        public string Detail;    // e.g. killing weapon id
        public float Value;      // damage, count, etc.
    }

    /// <summary>
    /// Run event log skeleton (W-11): an append-only list with running totals, written as JSON at run end.
    /// Totals give countable evidence for gameplay acceptance (shots, hits, kills per weapon, damage taken).
    /// Pre-sized to avoid allocation during combat; strings are shared ids, not new strings.
    /// </summary>
    public sealed class RunEventLog
    {
        public const int SchemaVersion = 1;

        private readonly List<RunEvent> _events;
        private readonly Dictionary<string, int> _shots = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _hits = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _killsByWeapon = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _killsByEnemy = new Dictionary<string, int>();

        public string BuildId { get; }
        public ulong Seed { get; }
        public bool RecordShotEvents { get; set; }  // off by default: shots are counted, not listed
        public int MaxEvents { get; }
        public int DroppedEvents { get; private set; }
        public float DamageTaken { get; private set; }
        public int TotalKills { get; private set; }
        public float EndTime { get; private set; }
        public string DeathCause { get; private set; }

        public IReadOnlyList<RunEvent> Events => _events;

        public RunEventLog(string buildId, ulong seed, int maxEvents = 20000)
        {
            BuildId = buildId ?? "dev";
            Seed = seed;
            MaxEvents = maxEvents;
            _events = new List<RunEvent>(System.Math.Min(maxEvents, 4096));
        }

        public void Add(float time, RunEventType type, string subject = null, string detail = null, float value = 0f)
        {
            switch (type)
            {
                case RunEventType.ShotFired:
                    Increment(_shots, subject);
                    if (!RecordShotEvents) return;
                    break;
                case RunEventType.EnemyHit:
                    Increment(_hits, subject);
                    return; // counted only; listing every pellet hit would flood the log
                case RunEventType.EnemyKilled:
                    TotalKills++;
                    Increment(_killsByEnemy, subject);
                    if (detail != null) Increment(_killsByWeapon, detail);
                    break;
                case RunEventType.PlayerDamaged:
                    DamageTaken += value;
                    break;
                case RunEventType.PlayerDied:
                    DeathCause = subject;
                    break;
                case RunEventType.RunEnded:
                    EndTime = time;
                    break;
            }

            if (_events.Count >= MaxEvents)
            {
                DroppedEvents++;
                return;
            }
            _events.Add(new RunEvent { Time = time, Type = type, Subject = subject, Detail = detail, Value = value });
        }

        public int ShotsFired(string weaponId) => Get(_shots, weaponId);
        public int Hits(string weaponId) => Get(_hits, weaponId);
        public int KillsWith(string weaponId) => Get(_killsByWeapon, weaponId);
        public int KillsOf(string enemyId) => Get(_killsByEnemy, enemyId);

        private static void Increment(Dictionary<string, int> d, string key)
        {
            key = key ?? "unknown";
            d.TryGetValue(key, out int v);
            d[key] = v + 1;
        }

        private static int Get(Dictionary<string, int> d, string key) =>
            key != null && d.TryGetValue(key, out int v) ? v : 0;

        public string ToJson()
        {
            var sb = new StringBuilder(256 + _events.Count * 64);
            sb.Append('{');
            Prop(sb, "schemaVersion", SchemaVersion); sb.Append(',');
            Prop(sb, "buildId", BuildId); sb.Append(',');
            Prop(sb, "seed", Seed.ToString(CultureInfo.InvariantCulture)); sb.Append(',');
            Prop(sb, "endTime", EndTime); sb.Append(',');
            Prop(sb, "deathCause", DeathCause); sb.Append(',');
            Prop(sb, "totalKills", TotalKills); sb.Append(',');
            Prop(sb, "damageTaken", DamageTaken); sb.Append(',');
            Prop(sb, "droppedEvents", DroppedEvents); sb.Append(',');
            Map(sb, "shotsByWeapon", _shots); sb.Append(',');
            Map(sb, "hitsByWeapon", _hits); sb.Append(',');
            Map(sb, "killsByWeapon", _killsByWeapon); sb.Append(',');
            Map(sb, "killsByEnemy", _killsByEnemy); sb.Append(',');
            Str(sb, "events"); sb.Append(":[");
            for (int i = 0; i < _events.Count; i++)
            {
                if (i > 0) sb.Append(',');
                RunEvent e = _events[i];
                sb.Append('{');
                Prop(sb, "t", e.Time); sb.Append(',');
                Prop(sb, "type", e.Type.ToString());
                if (e.Subject != null) { sb.Append(','); Prop(sb, "subject", e.Subject); }
                if (e.Detail != null) { sb.Append(','); Prop(sb, "detail", e.Detail); }
                if (e.Value != 0f) { sb.Append(','); Prop(sb, "value", e.Value); }
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static void Map(StringBuilder sb, string name, Dictionary<string, int> d)
        {
            Str(sb, name);
            sb.Append(":{");
            var keys = new List<string>(d.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                if (i > 0) sb.Append(',');
                Prop(sb, keys[i], d[keys[i]]);
            }
            sb.Append('}');
        }

        private static void Prop(StringBuilder sb, string name, string value)
        {
            Str(sb, name);
            sb.Append(':');
            if (value == null) sb.Append("null"); else Str(sb, value);
        }

        private static void Prop(StringBuilder sb, string name, int value)
        {
            Str(sb, name);
            sb.Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void Prop(StringBuilder sb, string name, float value)
        {
            Str(sb, name);
            sb.Append(':');
            if (float.IsNaN(value) || float.IsInfinity(value)) sb.Append("null");
            else sb.Append(value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
