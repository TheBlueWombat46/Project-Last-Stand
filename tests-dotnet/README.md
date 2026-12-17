# tests-dotnet

Plain .NET build of `Assets/_Project/Core` plus NUnit tests, so the simulation rules are tested without the Unity editor (ADR-02).

- `LastStand.Core/` compiles every `.cs` under `Assets/_Project/Core` as `netstandard2.1`, C# 9, warnings as errors.
- `LastStand.Core.Tests/` holds the tests (net8.0). The same tests can later be mirrored into Unity EditMode tests if needed.

Run: `dotnet test tests-dotnet/LastStand.sln`
