# Changelog

## Unreleased — M1 increment 1: engine-free combat core

- Core assembly `LastStand.Core` (no engine references): `Float2`/`Rect2` maths; seeded RNG with named streams (ADR-08); `Health` with invulnerability window; weapon stats, `WeaponState` (magazine, reserve, cooldown, reload, semi/auto, pellet spread) and `Loadout` (two primaries + secondary, switch delay, reload cancel on switch) for AC-M1-03; `PlayerMovement` (acceleration, sprint, optional stamina off by default); `EnemyBrain` (direct chase, telegraphed attack, recovery); `SpawnTimer`, `SpawnTable`, `SpawnPointPicker` (simple spawn timer instead of the Director, per M1 scope); `RunSession` + `RunEventLog` JSON skeleton (W-11).
- `PrototypeContent`: first-guess numbers for pistol (unlimited reserve, DEC-11), rifle, shotgun, walker and runner. To be tuned in X-1 playtests.
- `tests-dotnet/`: NUnit project compiling Core as netstandard2.1 / C# 9. CI workflow runs it on pull requests.
- Repo conventions: `.gitattributes` (LFS, UnityYAMLMerge), `.gitignore` exceptions for the test project.
