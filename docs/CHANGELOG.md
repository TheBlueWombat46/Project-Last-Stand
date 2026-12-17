# Changelog

## Unreleased — playtest 1 follow-ups (Core)

- `StallMonitor`: anti-stall reset. When more than half of alive enemies (min 4) have been in view for 15 s without taking damage, 1–2 random ones are reset to a spawn point (type and health kept, no reward); 15 s cooldown. All values data.
- `RoundController`: break periods. `TimedWaves` (default, tested first): 2 min combat, then remaining enemies cleared with no reward, 30 s break (ammo refill flag on, standing in for re-equipping until stations exist), spawning resumes at break end. `ClearRounds`: round ends when all its enemies die, next round after 10 s; debug-only time limit.
- Sprint off by default (`MovementSettings.SprintEnabled = false`); may return as a weaker upgrade.
- New run-log events: EnemyReset, CombatEnded, CombatStarted, EnemiesCleared.

## Unreleased — M1 increment 2: playable combat room

- Assemblies: `LastStand.Game` (Unity adapters over Core), `LastStand.Debug` (namespace `LastStand.DevTools`; compiled only in the editor and development builds via define constraint `UNITY_EDITOR || DEVELOPMENT_BUILD`), `LastStand.Editor` (tools), `LastStand.Tests.PlayMode`.
- Data assets (P3, AC-M1-02): `WeaponData`, `EnemyData`, `PlayerData`, `SpawnData`, `FeelData`, each converting to its Core type. **Last Stand > Generate Prototype Data** creates them in `Assets/_Project/Data` from `PrototypeContent` once and never overwrites; the assets are now the source of truth for tuning.
- **Last Stand > Build Combat Room Scene** regenerates `Assets/_Project/Scenes/CombatRoom.unity`: 24 x 14 room, four 2-unit doorways with spawn points 5 units outside, four obstacles, invisible outer bounds, fixed-zoom orthographic camera (size 6, DEC-02) with light smoothing. Sets the Player/Enemy/Wall layers (6/7/8) and Build Settings. Placeholder sprites (white square/circle) and Walker/Runner prefabs are created when missing.
- Input: `Assets/_Project/Input/LastStandControls.inputactions` (Move WASD/arrows, Aim mouse, Fire LMB, Sprint LShift, Reload R, Weapon1-3, CycleWeapon scroll, Restart Enter, DebugToggle F1).
- Player: Rigidbody2D driven by Core `PlayerMovement` (continuous collision, interpolation), faces the mouse; Core `Loadout` starts with pistol (held), rifle and shotgun; hitscan per pellet with layer mask (walls stop shots); knockback scaled by enemy resistance; Core `Health` with invulnerability window. Death ends the `RunSession`, writes the JSON run log to `Application.persistentDataPath/runlogs/`, and Enter restarts with a new seed. Quitting mid-run also writes a log.
- Enemies: `EnemyAgent` wraps Core `EnemyBrain` + `Health`; telegraph colour during wind-up; `ObjectPool` per archetype, pre-warmed (64 walkers, 32 runners); ticked from one manager loop. Spawning uses Core `SpawnTimer` + `SpawnTable` + `SpawnPointPicker` with the camera view and `RngStream.Spawns`. Enemies walk to the doorway entry before chasing directly (M1 has no flow field).
- Feel (from `FeelData`): screen shake per weapon and on player hit, hit-stop on kill, muzzle flash, enemy hit flash, pooled tracer lines, optional audio clips.
- HUD (uGUI, built in code): health, weapon, magazine / reserve (∞ for pistol), reload bar, kills, run time, death message. Dev overlay (editor/dev builds): build id, seed, alive enemies, FPS. F1 debug panel: god mode, spawner toggle, spawn walker/runner, spawn 50 walkers, refill ammo, kill all, time scale 0.25x/1x.
- Build: **Last Stand > Build Windows (Development)** or `BuildTool.BuildWindowsDevFromCommandLine` writes to `../Builds/M1`. The build id (git short hash + UTC time) is written to a git-ignored Resources file only for the duration of the build.
- Tests: EditMode `DataConversionTests` (every `WeaponStats` field carried by `WeaponData`; prototype weapons round-trip). PlayMode `PlayerWallCollisionTests` (AC-M1-01, sprinting into a wall at 0/30/-45/60/80 degrees for 3 s never crosses it) and `CombatRoomSmokeTests` (scene loads, spawner works, kills counted, pool reuse).

## Unreleased — M1 increment 2: Unity 6.3 project setup

- Unity project created at the repo root with editor 6000.3.10f1 (`ProjectSettings/ProjectVersion.txt`).
- Packages: 2D feature set, URP 17.3.0, Input System 1.18.0, Test Framework 1.6.0, uGUI, Timeline, IDE integrations. Unity's default extras (Ads, Analytics, Purchasing, Collab, XR, terrain/cloth/vehicles modules, AI Navigation) removed; add back only with a decision.
- Settings (W-6): Force Text serialization, Visible Meta Files, Input System package only, Linear colour space, 2D default behaviour mode. URP pipeline `Assets/_Project/Settings/Rendering/URP-2D.asset` with a 2D renderer, assigned in Graphics and every Quality level.
- `LastStand.Editor.ProjectSetup.Apply` (menu: Last Stand > Apply Project Setup) re-applies these settings; safe to run again.
- `Assets/Tests/EditMode` (`LastStand.Tests.EditMode`): smoke test proving Core compiles and runs inside Unity.

## Unreleased — M1 increment 1: engine-free combat core

- Core assembly `LastStand.Core` (no engine references): `Float2`/`Rect2` maths; seeded RNG with named streams (ADR-08); `Health` with invulnerability window; weapon stats, `WeaponState` (magazine, reserve, cooldown, reload, semi/auto, pellet spread) and `Loadout` (two primaries + secondary, switch delay, reload cancel on switch) for AC-M1-03; `PlayerMovement` (acceleration, sprint, optional stamina off by default); `EnemyBrain` (direct chase, telegraphed attack, recovery); `SpawnTimer`, `SpawnTable`, `SpawnPointPicker` (simple spawn timer instead of the Director, per M1 scope); `RunSession` + `RunEventLog` JSON skeleton (W-11).
- `PrototypeContent`: first-guess numbers for pistol (unlimited reserve, DEC-11), rifle, shotgun, walker and runner. To be tuned in X-1 playtests.
- `tests-dotnet/`: NUnit project compiling Core as netstandard2.1 / C# 9. CI workflow runs it on pull requests.
- Repo conventions: `.gitattributes` (LFS, UnityYAMLMerge), `.gitignore` exceptions for the test project.
