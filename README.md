# Project Last Stand

Top-down 2D zombie survival roguelite with base building. Single-player, PC.
Engine: **Unity 6.3 LTS**, C#, URP 2D.

Design and planning documents (GDD, specification review, architecture, roadmap) live in the project's shared files; `docs/` here holds repository-level conventions and logs.

## Layout

```
Assets/_Project/
  Core/      Engine-free simulation (asmdef LastStand.Core, noEngineReferences). Plain C# 9.
  Game/      Unity adapters (MonoBehaviours)            — added in the Unity setup step
  Data/      ScriptableObject assets (weapons, enemies) — added in the Unity setup step
tests-dotnet/  Plain .NET project that compiles Core/ and runs NUnit tests without Unity
docs/          Repository conventions, decision log, changelog, test and perf logs
```

## Running the Core tests (no Unity needed)

```
dotnet test tests-dotnet/LastStand.sln
```

Requires the .NET 8 SDK. The Core library targets `netstandard2.1` with `LangVersion 9` so anything that compiles here also compiles in Unity 6. CI runs the same command on every pull request.

## Current milestone

**M1 — Foundation and combat experiment.** See `docs/CHANGELOG.md` for what has landed.
