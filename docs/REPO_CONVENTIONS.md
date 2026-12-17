# Repository conventions (W-6)

- **Editor version** is pinned in `ProjectSettings/ProjectVersion.txt` (Unity 6.3 LTS). Change it only with an approved decision.
- **Unity settings:** Asset Serialization = Force Text; Version Control = Visible Meta Files. Always commit `.meta` files with their assets.
- **Git LFS** tracks binary art, audio and fonts (see `.gitattributes`). Run `git lfs install` once per machine.
- **UnityYAMLMerge** for scenes, prefabs and assets. One-time setup per machine (Windows, adjust the editor path):
  ```
  git config merge.unityyamlmerge.name "Unity SmartMerge"
  git config merge.unityyamlmerge.driver "\"C:/Program Files/Unity/Hub/Editor/<version>/Editor/Data/Tools/UnityYAMLMerge.exe\" merge -p %O %B %A %A"
  ```
- **Core is engine-free.** Nothing under `Assets/_Project/Core` may reference `UnityEngine`. C# 9 only (no file-scoped namespaces, global usings or record structs), because Unity 6 compiles C# 9.
- **Branches and PRs:** one branch and pull request per increment inside a milestone (W-2). Squash merge. Toni merges to `main`.
- **Commit messages** reference requirement or acceptance IDs where relevant, e.g. `AC-M1-03`, `REQ-CMB-03`.
- **Definition of Done (W-8):** builds; Core tests pass; new rules have tests; no new warnings; data assets validated; debug-only code behind the Debug assembly; CHANGELOG updated; PR lists what was verified and how.
- **Evidence (W-9):** test reports quote the command and counts. Performance entries record hardware, build id, scenario, seed, enemy count and p50/p95/p99 frame time. Nothing is reported that was not run.
