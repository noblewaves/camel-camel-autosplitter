# Changelog

## 1.0.0-rc.1 (2026-11-29)

First public release candidate for Camel Camel v2b (Windows).

- Auto start when the in-game timer starts; Game Time synced to the game's own timer.
- Splits: Pickaxe, Trowel, Boss Arena, Boss Phase 1, Boss Phase 2, Boss Phase 3, Finish.
- Optional reset on quitting to the title screen (off by default; finished runs are kept).
- Each split fires once per attempt and only on its own segment, so manual splits, skips
  and undos never cause double splits.
- Build check: Game Version shows `v2b` for the supported build, `Unsupported` otherwise.
- Optional, size-capped debug log.

Not yet verified: a complete natural run on Windows (see README > Test status).
