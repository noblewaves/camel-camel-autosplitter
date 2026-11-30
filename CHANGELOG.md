# Changelog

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
