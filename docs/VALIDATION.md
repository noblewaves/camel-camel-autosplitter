# Validation record

Version **1.0.0** for **Camel Camel v2b (Windows)**, LiveSplit 1.8.17, asl-help
`9a17c5e`. Recorded 2026-11-29.

## Natural runs on Windows

A runner used the release candidate (1.0.0-rc.1) for a practice session of about 110
attempts on the v2b Windows build, with the debug log on. From the log and the saved
splits file:

- Every attempt started automatically when *Play* was pressed.
- Pickaxe and Trowel split on the pickups in every attempt that got that far.
- Boss Arena split on the pyramid skip with the in-game time frozen at the arena load.
- 8 runs reached the credits. Each got Boss Phase 1, 2 and 3 and Finish automatically,
  in order, so all seven splits fired with no manual input.
- One of those runs fell out of bounds during the boss fight. The arena reloaded, the
  phase splits already taken were not repeated, and the remaining splits still fired.
- No attempt produced a duplicate or out-of-order split. When a segment had already been
  split by hand, the matching game event did not split again.
- Resets, quitting to the title screen and starting a new game run while LiveSplit still
  showed the old attempt behaved as documented in the README.

1.0.0 differs from the validated 1.0.0-rc.1 only in how Game Time is rounded: it now
truncates to whole milliseconds like the game's own display instead of rounding. That
change is covered by the `game_time_matches_game_display` scenario. It was also run
inside LiveSplit's real component on Windows, where the game's raw timer value
27.467388 s became exactly 27.467 s.

## Automated checks

- All 11 ASL actions compile as C# 5 (LiveSplit 1.8.x builds scripts with the .NET
  Framework compiler) and with the current Roslyn language version.
- LiveSplit 1.8.17's own ASL compiler accepts the script.
- 24 deterministic scenarios pass (`tests/harness fixtures`). Six deliberately planted
  bugs were each caught: dropped segment guard, no duplicate protection, wrong arena
  split time, reset of a finished run, loose item baseline, and rounded Game Time.

## Checklist for future builds

When the game updates or the script changes, repeat a natural run with the debug log on:

1. Use the supplied seven-segment splits file with all seven splits enabled and compare
   against Game Time.
2. Start at the title screen with LiveSplit reset and press Play: LiveSplit starts.
3. Pick up the pickaxe, then a trowel: one split for each.
4. Do the pyramid skip: Boss Arena splits when the arena loads.
5. Clear the dash, jump and spin phases: one split at each phase change.
6. Reach the credits: Finish splits, and Game Time equals the final time on screen.
7. Note any manual splits, skips, undos, pauses or out-of-bounds reloads.

Review `CamelCamel.log` for personal paths before sharing it. Never modify the game's
memory during a validation run.
