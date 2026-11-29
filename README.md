# Camel Camel LiveSplit Autosplitter

Load-free **in-game time**, **auto start** and **autosplits** for
[Camel Camel](https://www.speedrun.com/Camel_Camel) on Windows.

| | |
|---|---|
| Game | [Camel Camel](https://zaphe.itch.io/camel-camel) by Zaphe |
| Supported build | **v2b, Windows** (Unity 6000.3.19f1, Mono) |
| Timing | Game Time = the game's own timer (speedrun.com's default timing for this game) |
| Status | **1.0.0-rc.1** (release candidate, see [Test status](#test-status)) |

## Download and get started

**[Download the Windows package (v1.0.0-rc.1)](https://github.com/noblewaves/camel-camel-autosplitter/releases/download/v1.0.0-rc.1/CamelCamel-Autosplitter-1.0.0-rc.1.zip)** · [Release notes](https://github.com/noblewaves/camel-camel-autosplitter/releases/tag/v1.0.0-rc.1) · [Report a problem](https://github.com/noblewaves/camel-camel-autosplitter/issues/new/choose)

Requires [LiveSplit](https://livesplit.org/downloads/) for Windows and Camel Camel v2b.
Extract the ZIP, then follow **[manual installation](#manual-installation-available-now)** below.
No installer or administrator access is required. The game and LiveSplit are not bundled.

> **Release candidate:** Windows compilation, attachment, start and timer reads have
> been checked. A full natural Windows run (pickups, pyramid skip, boss and credits)
> is still pending. Please keep your manual split hotkey available and report any misses.

## Splits

Seven splits, in this order. Each one can be turned off in the settings.

| # | Segment | Splits when |
|---|---|---|
| 1 | Pickaxe | you pick up the pickaxe for the first time |
| 2 | Trowel | you pick up a trowel for the first time |
| 3 | Boss Arena | you arrive in the boss arena (pyramid skip). Split time = in-game time of the arena load (the in-game timer is frozen while it loads) |
| 4 | Boss Phase 1 | the dash phase ends and the jump phase begins |
| 5 | Boss Phase 2 | the jump phase ends and the spin phase begins |
| 6 | Boss Phase 3 | the last pillar breaks and the finale begins |
| 7 | Finish | the credits stop the in-game timer. Game Time then equals the final time the game shows |

The boss phase splits follow the game's own phase changes. Phase 1 therefore includes
the game's 5-second wait after the camel falls into the pit, and Phase 2 includes the
7-second wait after the camel is pushed over the void. The finale cinematic belongs to
the Finish segment.

**Start:** when the in-game timer starts, which happens when the Main scene loads after
you press *Play*.
**Reset (optional, off by default):** when you quit to the title screen. A run that
reached the credits is never reset automatically.

## Install

### Manual installation (available now)

1. Download [`CamelCamel.asl`](CamelCamel.asl) and
   [`Camel Camel - Any%.lss`](Camel%20Camel%20-%20Any%25.lss) (7 empty segments, no
   times) from this repository or the release ZIP.
2. Make sure `asl-help` is in your `LiveSplit\Components` folder. If it isn't, download
   [asl-help](https://github.com/just-ero/asl-help/raw/9a17c5ec7108aba1fe1932358703f4e6adaa6b2c/lib/asl-help)
   (no file extension) and put it in `LiveSplit\Components`.
3. Open the splits file: right-click LiveSplit > **Open Splits > From File...**
4. Right-click LiveSplit > **Edit Layout... > + > Control > Scriptable Auto Splitter**,
   then double-click it and set *Script Path* to `CamelCamel.asl`.
5. Right-click LiveSplit > **Compare Against > Game Time**, then save the layout.
6. Start from the game's title screen and press **Play**. Attaching midway through a
   run does not auto-start LiveSplit or replay earlier splits.

Use only **one** autosplitter instance: do not keep the manual layout component enabled
if you later activate this script through Edit Splits.

### LiveSplit catalogue integration (not yet available)

An entry is prepared for the community-maintained LiveSplit autosplitter catalogue.
Until its pull request is merged and the entry is available in your LiveSplit, use the
manual instructions above. Once listed: **Edit Splits > Game Name: Camel Camel > Activate**
will download the script and helper. You still need seven matching segments and **Game Time**.

## Settings

| Setting | Default | What it does |
|---|---|---|
| Pickaxe ... Finish | on | the seven splits above |
| Reset when you quit to the title screen | off | needs LiveSplit's own *Reset* box ticked too |
| Write a debug log | off | writes `CamelCamel.log` to the LiveSplit folder (capped at about 2 MB) |

Your splits file needs **one segment per enabled split, in the order above**. If you
turn a split off, delete its segment.

## How it behaves

- It **only reads** the game's memory. It never writes to the game, injects anything
  or presses keys.
- Each split fires **once per attempt**, and only while LiveSplit is on **that split's
  segment**:
  - If you split by hand first, the autosplitter does not split again.
  - If you skip a segment, its autosplit is dropped.
  - Undo never causes an instant double split.
- Pausing, arena reloads (out of bounds) and closing the game never start, split or
  reset anything. While the game is closed, Game Time keeps its last value.
- If LiveSplit (or the game) is started mid-run, the autosplitter follows the running
  in-game timer but does not replay splits for things that already happened.
- If you start a new game run while LiveSplit still shows the previous attempt, the new
  run is not mixed into it. Reset LiveSplit (or turn on the title-screen reset).

### Other categories

The script is built around the Any% route. **Quest%** and **100%** are not validated.
The same signals may be useful, but you will need your own splits file and testing.
Turn off the splits you do not use and keep the remaining segments in order.

## Troubleshooting

- **Nothing happens.** Check that the layout has the Scriptable Auto Splitter, that
  `Components\asl-help` exists, and that you compare against **Game Time**. Turn on
  *Write a debug log*, do a short run, and look at `CamelCamel.log` in the LiveSplit
  folder.
- **"Game Version: Unsupported"** in the Scriptable Auto Splitter settings means your
  game files are not the v2b Windows build. The script still tries, but splits may be
  missing.
- **A split didn't fire.** Split by hand. The next autosplits keep working as long as
  LiveSplit is on the right segment. Please open an issue with your `CamelCamel.log`.

## Test status

Release candidate. **Verified:**

- The script compiles and loads with LiveSplit 1.8.17's own ASL compiler and the
  pinned asl-help.
- On the v2b Windows build: asl-help reads the game, the version check matches, the
  in-game-timer start is detected, LiveSplit auto-starts, the item scan finds the
  pickaxe and both trowels, and Game Time follows the in-game timer.
- The event-handling logic is covered by 23 fixture scenarios. Five deliberate bugs
  were each caught by those tests.
- Every split type, plus start, menu pause and quit to title, was exercised against
  the real game memory of the v2b Linux build. In a disposable test copy, the item
  pickups and boss phases were simulated by writing values to memory.

**Not yet verified:** a complete natural Windows run with real pickups, a real pyramid
skip and the real boss fight. A successful validation run is required before promotion to 1.0.0.
See the [validation checklist](docs/VALIDATION.md) for what to record.

## Development

See the [test instructions](https://github.com/noblewaves/camel-camel-autosplitter/blob/main/tests/README.md) to run the tests.

## Credits and license

Autosplitter by noblewaves. It uses [asl-help](https://github.com/just-ero/asl-help) by
Ero, which LiveSplit downloads separately; this repository does not include it.
Camel Camel is © Zaphe. This repository contains no game files or game code.

Licensed under the [MIT License](LICENSE).
