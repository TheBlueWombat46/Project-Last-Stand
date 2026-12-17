using System.IO;
using LastStand.Core.Content;
using LastStand.Core.Spawning;
using LastStand.Game;
using UnityEditor;
using UnityEngine;

namespace LastStand.Editor
{
    /// <summary>
    /// Creates the M1 data assets from Core PrototypeContent, once. Existing assets are never overwritten:
    /// after generation the assets are the source of truth and are tuned in the Inspector (AC-M1-02).
    /// </summary>
    public static class PrototypeDataGenerator
    {
        public const string DataRoot = "Assets/_Project/Data";
        public const string PistolPath = DataRoot + "/Weapons/Pistol.asset";
        public const string RiflePath = DataRoot + "/Weapons/Rifle.asset";
        public const string ShotgunPath = DataRoot + "/Weapons/Shotgun.asset";
        public const string WalkerPath = DataRoot + "/Enemies/Walker.asset";
        public const string RunnerPath = DataRoot + "/Enemies/Runner.asset";
        public const string PlayerPath = DataRoot + "/PlayerData.asset";
        public const string SpawnPath = DataRoot + "/SpawnData.asset";
        public const string FeelPath = DataRoot + "/FeelData.asset";
        public const string RoundPath = DataRoot + "/RoundData.asset";

        [MenuItem("Last Stand/Generate Prototype Data")]
        public static void Generate()
        {
            int created = 0;
            Directory.CreateDirectory(DataRoot + "/Weapons");
            Directory.CreateDirectory(DataRoot + "/Enemies");
            AssetDatabase.Refresh();

            created += CreateIfMissing<WeaponData>(PistolPath, w => { w.CopyFrom(PrototypeContent.Pistol()); w.fireShake = 0.08f; w.tracerColor = new Color(1f, 0.95f, 0.6f); });
            created += CreateIfMissing<WeaponData>(RiflePath, w => { w.CopyFrom(PrototypeContent.Rifle()); w.fireShake = 0.06f; w.tracerColor = new Color(1f, 0.8f, 0.4f); });
            created += CreateIfMissing<WeaponData>(ShotgunPath, w => { w.CopyFrom(PrototypeContent.Shotgun()); w.fireShake = 0.3f; w.tracerColor = new Color(1f, 0.6f, 0.3f); });

            created += CreateIfMissing<EnemyData>(WalkerPath, e =>
            {
                e.CopyFrom(PrototypeContent.Walker());
                e.radius = 0.3f;
                e.color = new Color(0.45f, 0.75f, 0.35f);
                e.poolPrewarm = 64;
            });
            created += CreateIfMissing<EnemyData>(RunnerPath, e =>
            {
                e.CopyFrom(PrototypeContent.Runner());
                e.radius = 0.26f;
                e.color = new Color(0.75f, 0.4f, 0.9f);
                e.poolPrewarm = 32;
            });

            created += CreateIfMissing<PlayerData>(PlayerPath, p =>
            {
                p.CopyFrom(PrototypeContent.PlayerMovement());
                p.maxHealth = PrototypeContent.PlayerMaxHealth;
                p.invulnerability = PrototypeContent.PlayerInvulnerability;
            });

            created += CreateIfMissing<FeelData>(FeelPath, f => { });
            created += CreateIfMissing<RoundData>(RoundPath, r => r.CopyFrom(new LastStand.Core.Run.RoundSettings()));

            created += CreateIfMissing<SpawnData>(SpawnPath, s =>
            {
                s.CopyTimerFrom(new SpawnTimerSettings());
                foreach (SpawnTableEntry entry in PrototypeContent.SpawnTable().Entries)
                {
                    EnemyData enemy = FindEnemy(entry.EnemyId);
                    if (enemy == null)
                    {
                        Debug.LogWarning($"[PrototypeData] No EnemyData with id '{entry.EnemyId}' for the spawn table");
                        continue;
                    }
                    s.entries.Add(new SpawnData.Entry { enemy = enemy, weight = entry.Weight, availableAfter = entry.AvailableAfter });
                }
            });

            AssetDatabase.SaveAssets();
            Debug.Log($"[PrototypeData] Created {created} asset(s) in {DataRoot}; existing assets left unchanged.");
        }

        private static EnemyData FindEnemy(string id)
        {
            foreach (string path in new[] { WalkerPath, RunnerPath })
            {
                var e = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
                if (e != null && e.id == id) return e;
            }
            return null;
        }

        private static int CreateIfMissing<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return 0;
            T asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return 1;
        }
    }
}
