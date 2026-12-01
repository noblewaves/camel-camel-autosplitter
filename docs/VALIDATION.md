# Validation record

## 1.1.0: game versions v1, v2, v2a, v2b (2026-11-30)

- **Natural v2 run on Windows** (LiveSplit 1.8.17, asl-help `9a17c5e`, the 4-segment
  `Camel Camel - Any% (v2).lss`, debug log on). The build check reported `v2`. Over 11
  attempts, every attempt started automatically and Pickaxe split in each one that got
  that far. The completed run split Pickaxe (15.200), Trowel (39.124), Boss Arena
  (50.679, boss read at the finale on arrival) and Finish (68.194), all automatically.
  There were no warnings or duplicate splits. Starting a new game run while LiveSplit
  was still timing the previous one was ignored, as documented.

- **Build comparison.** All four Windows builds from itch.io were decompiled and their
  scenes read. `UnityPlayer.dll`, the game EXE and the Mono runtime are identical.
  `Timer`, `FadeScreen`, `Item` and `SceneLoader` are identical, `EvilCamelFight` has the
  same fields everywhere, and the Main scene's item settings (1 pickaxe, 2 trowels) are
  identical. The only difference that matters for splitting: v2's arena has
  `EvilCamelFight.debugMode = 1` with `debugPhase = finale`, and v2's code honours it, so
  the boss starts at the finale (the devlog's v2a hotfix: "Disabled debug code that
  skipped the boss fight"). v1 has the same code but `debugMode = 0`.
- **Live run on the real v2 game** (Linux build of v2, same game code as the Windows
  build; disposable copy whose arena trigger was enlarged so Main leads straight to the
  arena; read-only attach; 5-segment run Boss Arena, Phase 1-3, Finish with the v2
  profile): auto start, item scan found 1 pickaxe and 2 trowels, the boss read as phase
  4 (finale) right after the arena load, Boss Arena split at the frozen load time
  (1.040), the three boss phase segments were skipped, and Finish split when the credits
  stopped the in-game timer (18.617). Run ended.
- **LiveSplit 1.8.17's own ASL compiler** (Windows) accepts the script, including the
  `TimerModel` call that skips segments.
- **30 deterministic scenarios** pass: the 24 from 1.0.0 unchanged, plus v2 with the
  7-segment and the 4-segment file, a boss first seen at intro then jumping to the
  finale, undo back onto a skipped segment, attaching inside the v2 arena, and a
  4-segment file on a build with the boss fight. Three planted bugs (no skip, boss
  events on v2, no 4-segment mapping) were each caught.

## 1.0.0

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
