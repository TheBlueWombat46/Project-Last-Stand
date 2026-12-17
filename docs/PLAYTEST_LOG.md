# Playtest log

One entry per session. Numbers come from the run log the build writes on death or quit
(`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Project-Last-Stand\runlogs\`). Only values present in the log are quoted.

## Session 1 — 2026-12-17

| | |
|---|---|
| Tester | Toni |
| Build id | `867aeeb-20261217-0021` (Windows development build) |
| Duration | ~5 min (tester) · 317.3 s run time (log) |
| Weapons used | Pistol only |
| Debug options | None |
| Run log | `run-20261216-185905-639330680795327714.json` |

### Run-log numbers

| Metric | Value |
|---|---|
| Seed | 639330680795327714 |
| End time | 317.283 s |
| Outcome / death cause | Died · walker |
| Enemies spawned | 175 |
| Kills | 135 total: 109 walkers, 26 runners (all with the pistol) |
| Pistol shots / hits | 447 shots / 412 hits |
| Reloads started | 38 |
| Damage taken | 100 over 9 hits |
| Dropped events | 0 |

### Tester notes

- "Most of the base gameplay feels good."
- Starting zombie health felt a little high. The pistol should feel useful at first, then fall off quickly as pressure rises.
- Target: at the start, walkers die in 2 pistol shots and runners in 1.
- No enemy health progression until player progression exists to balance against.
- **Room size:** likes the size, but it feels slightly too spacious. It must not feel cramped either: the player will spend a lot of time in the starting room as they build outward, so it has to stay a good place to be. Noted for room design; no change now.
- **Enemy train / stall:** at one point kills were too slow and all 40 alive zombies were in the room. Toni could keep them bunched centrally in a train and only faced 1–2 at a time from the side, which made it easy. Requested an anti-stall reset: if most enemies have taken no damage and have stayed alive in the player's view for over 15 s, reset 1–2 random zombies and restart the timer.
- **Sprint:** remove it for now. Enemies cannot keep up even without sprinting, so sprint makes it trivial. A weaker sprint may come back later as an upgrade.
- **Break periods:** add time to reset from the tension. Test two round types, timed waves first:
  1. Timed waves: 2 min of combat; when the timer ends all zombies die with no score for the player; then 30 s to reset and re-equip; spawning resumes as soon as that timer ends.
  2. Clear-the-round (later comparison): no timer except for debugging; the round ends when every enemy is killed and the next round starts spawning after a 10 s delay.

### Changes made

- **Enemy health:** walker 36 → 24 (2 pistol shots at 12 damage), runner 22 → 12 (1 shot). Applied to the
  `Walker`/`Runner` data assets and `PrototypeContent` defaults. EditMode `TuningTargetTests` locks the target.
- **Sprint off:** `PlayerData.sprintEnabled` (default false) feeds Core `MovementSettings.SprintEnabled`; Shift does nothing.
- **Anti-stall reset:** Core `StallMonitor` wired into `EnemyManager`. An enemy's timer runs while it is inside the
  camera view and resets when it takes damage or leaves view. When more than half of alive enemies (minimum 4) have
  been idle in view for 15 s, 1–2 random ones are moved to a spawn point outside view, keeping type and current
  health, with no reward; 15 s cooldown. Logged as `EnemyReset`; the dev overlay counts resets. Values in
  `SpawnData > Anti-stall reset`.
- **Timed waves (default):** `RoundData` asset; Core `RoundController` ticked on gameplay time. 2 min combat, then
  all enemies are removed with no kill credit (`CombatEnded`, `EnemiesCleared` logged), ammo is refilled (stand-in for
  re-equipping), 30 s break with no spawning, then the next wave. The spawn timer only runs during combat, so its
  pressure ramp carries across waves and the first spawn comes within one interval of the break ending.
  HUD: "Round N — Combat m:ss" / "Break m:ss".
- **Clear rounds (comparison, not default):** switch in the F1 panel (restarts the run). Round ends when all its
  enemies are killed (20 in round 1, +6 per round); next round after 10 s. HUD: "Round N — X left".
- F1 panel: skip phase, switch round mode, anti-stall toggle.
- **Room size:** no change (noted for room design).

Build for session 2: see the next entry's build id.
