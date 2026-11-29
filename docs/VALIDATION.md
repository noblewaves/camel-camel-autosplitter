# Release-candidate validation

Version: **1.0.0-rc.1**. Target: **Camel Camel v2b for Windows**, LiveSplit 1.8.17.

## What has been checked

- All 11 ASL actions compile as C# 5 and with the current Roslyn language version.
- LiveSplit 1.8.17's own ASL compiler accepts the script.
- 23 deterministic fixture scenarios pass; five deliberate logic mutations were caught.
- A Windows test host running LiveSplit's actual ASL component and pinned asl-help
  attached read-only to the v2b game, identified the build, detected a real run start,
  found one pickaxe and two trowels, and followed the in-game timer.
- A disposable Linux game copy exercised every event type. Pickups and phase changes
  were simulated; this is **not** evidence of a natural Windows run.

The Windows component test was not a complete run inside the LiveSplit GUI.

## Full-run checklist (still pending)

1. Install the release, select Game Time, enable **Write a debug log**, and use the
   supplied seven-segment splits file with all seven events enabled.
2. Start at the title screen with LiveSplit reset. Press Play: confirm auto-start.
3. Pick up the pickaxe, then a trowel: confirm one split for each pickup.
4. Do the pyramid skip: confirm Boss Arena splits when the arena loads.
5. Complete the dash, jump and spin phases: confirm one split at each phase change.
   The first two include the game's 5-second / 7-second phase-transition waits.
6. Reach the credits: confirm Finish and compare LiveSplit Game Time with the game's
   displayed final time. Save the splits.
7. Record any manual splits/skips/undos and any pauses or out-of-bounds reloads.

For a report, include the release version, game build, LiveSplit version, enabled
splits, `CamelCamel.log`, and optionally a recording/timestamps. Review logs for
personal paths or other private data before posting them publicly.

Separately check optional title reset and process restart on Windows. Do not change
the game's memory or use the developer simulation harness during a validation run.

## Release gate

Do not call 1.0.0 stable until a natural Windows run confirms all seven splits and
final Game Time, and any failures found in that run are fixed and retested.
