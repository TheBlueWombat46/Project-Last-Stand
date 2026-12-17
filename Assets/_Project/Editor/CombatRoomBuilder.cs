using System.Collections.Generic;
using System.IO;
using LastStand.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastStand.Editor
{
    /// <summary>
    /// Builds Assets/_Project/Scenes/CombatRoom.unity from code so the M1 room is reproducible:
    /// a 24 x 14 room with four 2-unit doorways, spawn points outside them, a few obstacles,
    /// placeholder sprites, player, pools, HUD and camera. Data assets and enemy prefabs are created
    /// only when missing; the scene itself is regenerated every time.
    /// Batch mode: -executeMethod LastStand.Editor.CombatRoomBuilder.BuildFromCommandLine
    /// </summary>
    public static class CombatRoomBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/CombatRoom.unity";
        private const string ArtFolder = "Assets/_Project/Art/Placeholder";
        private const string SquarePath = ArtFolder + "/Square.png";
        private const string CirclePath = ArtFolder + "/Circle.png";
        private const string PrefabFolder = "Assets/_Project/Prefabs";
        private const string InputPath = "Assets/_Project/Input/LastStandControls.inputactions";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        // Room layout (world units). Interior is x in [-12, 12], y in [-7, 7]; walls are 1 unit thick outside it.
        private const float HalfW = 12f, HalfH = 7f, Wall = 1f, Door = 2f, SpawnOutside = 5f, EntryInside = 1.5f;

        private static readonly Color FloorColor = new Color(0.16f, 0.17f, 0.19f);
        private static readonly Color OutsideColor = new Color(0.09f, 0.1f, 0.1f);
        private static readonly Color WallColor = new Color(0.42f, 0.44f, 0.48f);
        private static readonly Color ObstacleColor = new Color(0.33f, 0.3f, 0.27f);
        private static readonly Color PlayerColor = new Color(0.3f, 0.8f, 1f);

        private static Sprite _square, _circle;
        private static Material _unlit;

        [MenuItem("Last Stand/Build Combat Room Scene")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureLayers();
            PrototypeDataGenerator.Generate();
            _square = EnsureSprite(SquarePath, 4, false, 4);
            _circle = EnsureSprite(CirclePath, 64, true, 64);
            _unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            if (_unlit == null) Debug.LogWarning("[CombatRoom] URP Sprite-Unlit-Default material not found; using the renderer default.");

            var walker = AssetDatabase.LoadAssetAtPath<EnemyData>(PrototypeDataGenerator.WalkerPath);
            var runner = AssetDatabase.LoadAssetAtPath<EnemyData>(PrototypeDataGenerator.RunnerPath);
            EnemyAgent walkerPrefab = EnsureEnemyPrefab("Walker", walker);
            EnemyAgent runnerPrefab = EnsureEnemyPrefab("Runner", runner);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene (Single) unloads unused assets, so reload everything loaded above.
            _square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            _circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            _unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            walker = AssetDatabase.LoadAssetAtPath<EnemyData>(PrototypeDataGenerator.WalkerPath);
            runner = AssetDatabase.LoadAssetAtPath<EnemyData>(PrototypeDataGenerator.RunnerPath);
            walkerPrefab = AssetDatabase.LoadAssetAtPath<EnemyAgent>(PrefabFolder + "/Walker.prefab");
            runnerPrefab = AssetDatabase.LoadAssetAtPath<EnemyAgent>(PrefabFolder + "/Runner.prefab");

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f; // DEC-02 fixed zoom; the whole room is not on screen
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();

            // Room
            var room = new GameObject("Room").transform;
            Block("Outside", room, Vector2.zero, new Vector2(46f, 36f), OutsideColor, -20, false);
            Block("Floor", room, Vector2.zero, new Vector2(HalfW * 2f, HalfH * 2f), FloorColor, -10, false);
            float sideLen = HalfW + Wall - Door * 0.5f;             // top/bottom segment length (covers corners)
            float sideX = Door * 0.5f + sideLen * 0.5f;
            float topY = HalfH + Wall * 0.5f;
            Block("Wall Top L", room, new Vector2(-sideX, topY), new Vector2(sideLen, Wall), WallColor, 0, true);
            Block("Wall Top R", room, new Vector2(sideX, topY), new Vector2(sideLen, Wall), WallColor, 0, true);
            Block("Wall Bottom L", room, new Vector2(-sideX, -topY), new Vector2(sideLen, Wall), WallColor, 0, true);
            Block("Wall Bottom R", room, new Vector2(sideX, -topY), new Vector2(sideLen, Wall), WallColor, 0, true);
            float vertLen = HalfH - Door * 0.5f;
            float vertY = Door * 0.5f + vertLen * 0.5f;
            float sideWallX = HalfW + Wall * 0.5f;
            Block("Wall Left T", room, new Vector2(-sideWallX, vertY), new Vector2(Wall, vertLen), WallColor, 0, true);
            Block("Wall Left B", room, new Vector2(-sideWallX, -vertY), new Vector2(Wall, vertLen), WallColor, 0, true);
            Block("Wall Right T", room, new Vector2(sideWallX, vertY), new Vector2(Wall, vertLen), WallColor, 0, true);
            Block("Wall Right B", room, new Vector2(sideWallX, -vertY), new Vector2(Wall, vertLen), WallColor, 0, true);

            Block("Obstacle NW", room, new Vector2(-6f, 3.5f), new Vector2(2.5f, 1f), ObstacleColor, 0, true);
            Block("Obstacle SE", room, new Vector2(6f, -3.5f), new Vector2(2.5f, 1f), ObstacleColor, 0, true);
            Block("Obstacle SW", room, new Vector2(-6f, -3.5f), new Vector2(1f, 1.5f), ObstacleColor, 0, true);
            Block("Obstacle NE", room, new Vector2(6f, 3.5f), new Vector2(1f, 1.5f), ObstacleColor, 0, true);

            // Invisible outer bounds so nothing leaves the play space through a doorway.
            var bounds = new GameObject("Outer Bounds").transform;
            bounds.SetParent(room, false);
            Block("Bound N", bounds, new Vector2(0f, 18f), new Vector2(48f, 1f), Color.clear, 0, true, false);
            Block("Bound S", bounds, new Vector2(0f, -18f), new Vector2(48f, 1f), Color.clear, 0, true, false);
            Block("Bound W", bounds, new Vector2(-23f, 0f), new Vector2(1f, 36f), Color.clear, 0, true, false);
            Block("Bound E", bounds, new Vector2(23f, 0f), new Vector2(1f, 36f), Color.clear, 0, true, false);

            // Spawn points 5 units outside each doorway, with an entry point just inside it.
            var spawnRoot = new GameObject("Spawn Points").transform;
            var points = new List<SpawnPoint>
            {
                SpawnPointAt("Spawn North", spawnRoot, new Vector2(0f, HalfH + SpawnOutside), new Vector2(0f, HalfH - EntryInside)),
                SpawnPointAt("Spawn South", spawnRoot, new Vector2(0f, -HalfH - SpawnOutside), new Vector2(0f, -HalfH + EntryInside)),
                SpawnPointAt("Spawn West", spawnRoot, new Vector2(-HalfW - SpawnOutside, 0f), new Vector2(-HalfW + EntryInside, 0f)),
                SpawnPointAt("Spawn East", spawnRoot, new Vector2(HalfW + SpawnOutside, 0f), new Vector2(HalfW - EntryInside, 0f)),
            };

            // Player
            var playerData = AssetDatabase.LoadAssetAtPath<PlayerData>(PrototypeDataGenerator.PlayerPath);
            PlayerController player = BuildPlayer(playerData);

            // Systems
            var gameGo = new GameObject("Game");
            var sfx = gameGo.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            var game = gameGo.AddComponent<CombatRoomGame>();
            var enemies = new GameObject("Enemies").AddComponent<EnemyManager>();
            var tracers = new GameObject("Tracers").AddComponent<TracerPool>();
            Set(tracers, "material", _unlit);
            var hud = new GameObject("HUD").AddComponent<Hud>();

            var so = new SerializedObject(game);
            so.FindProperty("playerData").objectReferenceValue = playerData;
            so.FindProperty("feelData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<FeelData>(PrototypeDataGenerator.FeelPath);
            so.FindProperty("spawnData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpawnData>(PrototypeDataGenerator.SpawnPath);
            so.FindProperty("roundData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RoundData>(PrototypeDataGenerator.RoundPath);
            SetArray(so.FindProperty("startingWeapons"), new Object[]
            {
                AssetDatabase.LoadAssetAtPath<WeaponData>(PrototypeDataGenerator.PistolPath),
                AssetDatabase.LoadAssetAtPath<WeaponData>(PrototypeDataGenerator.RiflePath),
                AssetDatabase.LoadAssetAtPath<WeaponData>(PrototypeDataGenerator.ShotgunPath),
            });
            SerializedProperty pools = so.FindProperty("enemyPools");
            pools.arraySize = 2;
            pools.GetArrayElementAtIndex(0).FindPropertyRelative("data").objectReferenceValue = walker;
            pools.GetArrayElementAtIndex(0).FindPropertyRelative("prefab").objectReferenceValue = walkerPrefab;
            pools.GetArrayElementAtIndex(1).FindPropertyRelative("data").objectReferenceValue = runner;
            pools.GetArrayElementAtIndex(1).FindPropertyRelative("prefab").objectReferenceValue = runnerPrefab;
            so.FindProperty("controls").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("cameraFollow").objectReferenceValue = follow;
            so.FindProperty("enemies").objectReferenceValue = enemies;
            so.FindProperty("tracers").objectReferenceValue = tracers;
            so.FindProperty("hud").objectReferenceValue = hud;
            so.FindProperty("sfx").objectReferenceValue = sfx;
            SetArray(so.FindProperty("spawnPoints"), points.ToArray());
            so.FindProperty("roomBounds").rectValue = new Rect(-HalfW, -HalfH, HalfW * 2f, HalfH * 2f);
            so.ApplyModifiedPropertiesWithoutUndo();

            if (walker == null || runner == null || walkerPrefab == null || runnerPrefab == null)
                throw new System.InvalidOperationException("[CombatRoom] Enemy data or prefabs missing after scene creation");

            if (so.FindProperty("controls").objectReferenceValue == null)
                Debug.LogError($"[CombatRoom] Input actions not found at {InputPath}");

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[CombatRoom] Built {ScenePath} and set it as the only scene in Build Settings.");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static PlayerController BuildPlayer(PlayerData data)
        {
            var go = new GameObject("Player");
            go.layer = Layers.Player;
            go.AddComponent<Rigidbody2D>();
            go.AddComponent<CircleCollider2D>().radius = data.colliderRadius;
            var motor = go.AddComponent<PlayerMotor>();
            Set(motor, "data", data);
            var controller = go.AddComponent<PlayerController>();

            float d = data.colliderRadius * 2f;
            SpriteRenderer body = SpriteChild("Body", go.transform, _circle, Vector2.zero, new Vector2(d, d), PlayerColor, 10);
            var facing = new GameObject("Facing").transform;
            facing.SetParent(go.transform, false);
            SpriteChild("Barrel", facing, _square, new Vector2(0.42f, 0f), new Vector2(0.45f, 0.14f), new Color(0.85f, 0.9f, 0.95f), 11);
            SpriteRenderer flash = SpriteChild("MuzzleFlash", facing, _circle, new Vector2(0.7f, 0f), new Vector2(0.35f, 0.35f), new Color(1f, 0.9f, 0.4f), 16);
            flash.enabled = false;

            var so = new SerializedObject(controller);
            so.FindProperty("facing").objectReferenceValue = facing;
            so.FindProperty("bodyRenderer").objectReferenceValue = body;
            so.FindProperty("muzzleFlash").objectReferenceValue = flash;
            so.ApplyModifiedPropertiesWithoutUndo();
            return controller;
        }

        private static EnemyAgent EnsureEnemyPrefab(string name, EnemyData data)
        {
            Directory.CreateDirectory(PrefabFolder);
            string path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyAgent>(path);
            if (existing != null) return existing;

            var go = new GameObject(name);
            go.layer = Layers.Enemy;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<CircleCollider2D>().radius = 0.5f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circle;
            sr.color = data.color;
            sr.sortingOrder = 5;
            if (_unlit != null) sr.sharedMaterial = _unlit;
            var agent = go.AddComponent<EnemyAgent>();
            Set(agent, "body", sr);
            go.transform.localScale = Vector3.one * (data.radius * 2f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<EnemyAgent>();
        }

        private static SpawnPoint SpawnPointAt(string name, Transform parent, Vector2 position, Vector2 entry)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sp = go.AddComponent<SpawnPoint>();
            var e = new GameObject("Entry").transform;
            e.SetParent(go.transform, false);
            e.position = entry;
            sp.entry = e;
            return sp;
        }

        private static void Block(string name, Transform parent, Vector2 center, Vector2 size, Color color, int order, bool solid, bool visible = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            if (visible)
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _square;
                sr.color = color;
                sr.sortingOrder = order;
                if (_unlit != null) sr.sharedMaterial = _unlit;
            }
            if (solid)
            {
                go.layer = Layers.Wall;
                go.AddComponent<BoxCollider2D>().size = Vector2.one;
                go.isStatic = true;
            }
        }

        private static SpriteRenderer SpriteChild(string name, Transform parent, Sprite sprite, Vector2 localPos, Vector2 scale, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            go.layer = parent.gameObject.layer;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (_unlit != null) sr.sharedMaterial = _unlit;
            return sr;
        }

        private static Sprite EnsureSprite(string path, int size, bool circle, int pixelsPerUnit)
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float r = size * 0.5f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 1f;
                    if (circle)
                    {
                        float dx = x + 0.5f - r, dy = y + 0.5f - r;
                        a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || Mathf.Abs(importer.spritePixelsPerUnit - pixelsPerUnit) > 0.01f)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.filterMode = circle ? FilterMode.Bilinear : FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureLayers()
        {
            Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var so = new SerializedObject(tagManager);
            SerializedProperty layers = so.FindProperty("layers");
            SetLayer(layers, Layers.Player, "Player");
            SetLayer(layers, Layers.Enemy, "Enemy");
            SetLayer(layers, Layers.Wall, "Wall");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            SerializedProperty p = layers.GetArrayElementAtIndex(index);
            if (!string.IsNullOrEmpty(p.stringValue) && p.stringValue != name)
                Debug.LogWarning($"[CombatRoom] Layer {index} was '{p.stringValue}', renaming to '{name}'");
            p.stringValue = name;
        }

        private static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
