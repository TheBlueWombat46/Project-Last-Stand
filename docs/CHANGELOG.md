# Changelog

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
