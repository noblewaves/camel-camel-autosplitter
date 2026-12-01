# Changelog

## 1.1.0 (2026-11-30)

One script for every Windows build of the game: v1, v2, v2a and v2b.

- Validated in a natural v2 run on Windows (LiveSplit 1.8.17, v2 splits file): Game
  Version showed `v2`, and Pickaxe, Trowel, Boss Arena and Finish all split
  automatically.

- Build check now knows v1, v2, v2a and v2b (*Game Version* shows the build). They share
  the Unity player, the Mono runtime, every class and field the splitter reads and the
  Main scene's item settings, so the same signals work on all of them.
- v2 has no boss fight: it shipped with the fight's debug skip switched on (fixed in the
  v2a hotfix), so the finale starts as soon as the arena loads. On v2 the boss phase
  splits never fire. With a 7-segment splits file their segments are skipped
  automatically after the Boss Arena split, so Finish still splits at the credits.
- New `Camel Camel - Any% (v2).lss` (Pickaxe, Trowel, Boss Arena, Finish). A splits
  file without the boss phase segments now works on every version, even while those
  splits are ticked in the settings.
- Both splits files carry speedrun.com's *Version Range* (`v2` / `v2a / v2b`).
- v2a and v2b behave exactly as in 1.0.0 (all 24 earlier scenarios unchanged).

## 1.0.0 (2026-11-29)

First stable release for Camel Camel v2b (Windows).

- Validated in natural runs on Windows: across about 110 attempts, every run that reached
  the credits got all seven splits automatically and in order, including a run with an
  arena reload during the boss fight. No duplicate or out-of-order splits.
- Game Time now shows exactly the milliseconds the game displays. The game truncates its
  timer to whole milliseconds; 1.0.0-rc.1 rounded instead, so it could read 1 ms higher
  than the game's final-time screen. Debug-log times use the same value.
- No other behaviour changes from 1.0.0-rc.1.

## 1.0.0-rc.1 (2026-11-29)

First public release candidate for Camel Camel v2b (Windows).

- Auto start when the in-game timer starts; Game Time synced to the game's own timer.
- Splits: Pickaxe, Trowel, Boss Arena, Boss Phase 1, Boss Phase 2, Boss Phase 3, Finish.
- Optional reset on quitting to the title screen (off by default; finished runs are kept).
- Each split fires once per attempt and only on its own segment, so manual splits, skips
  and undos never cause double splits.
- Build check: Game Version shows `v2b` for the supported build, `Unsupported` otherwise.
- Optional, size-capped debug log.
