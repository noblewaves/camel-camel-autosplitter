# Camel Camel LiveSplit Autosplitter

[![tests](https://github.com/noblewaves/camel-camel-autosplitter/actions/workflows/tests.yml/badge.svg)](https://github.com/noblewaves/camel-camel-autosplitter/actions/workflows/tests.yml)

Load-free **in-game time**, **auto start** and **autosplits** for
[Camel Camel](https://www.speedrun.com/Camel_Camel) on Windows.

| | |
|---|---|
| Game | [Camel Camel](https://zaphe.itch.io/camel-camel) by Zaphe |
| Supported builds | **v2, v2a and v2b, Windows** (also v1), Unity 6000.3.19f1, Mono. See [Game versions](#game-versions) |
| Timing | Game Time = the game's own timer, to the millisecond exactly as the game shows it (speedrun.com's default timing for this game) |
| Version | **1.1.0**, validated in natural runs on Windows (v2 and v2b, see [Validation](docs/VALIDATION.md)) |

## Download

**[Download the Windows package (v1.1.0)](https://github.com/noblewaves/camel-camel-autosplitter/releases/download/v1.1.0/CamelCamel-Autosplitter-1.1.0.zip)** · [Latest release](https://github.com/noblewaves/camel-camel-autosplitter/releases/latest) · [Report a problem](https://github.com/noblewaves/camel-camel-autosplitter/issues/new/choose)

Requires [LiveSplit](https://livesplit.org/downloads/) for Windows and the Windows build of
Camel Camel v2, v2a or v2b.
Extract the ZIP, then follow the [installation steps](#install) below. No installer or
administrator access is needed, and the game and LiveSplit are not bundled.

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
| 7 | Finish | the credits stop the in-game timer. Game Time then equals the final time the game shows, to the millisecond |

The boss phase splits follow the game's own phase changes. Phase 1 therefore includes
the game's 5-second wait after the camel falls into the pit, and Phase 2 includes the
7-second wait after the camel is pushed over the void. The finale cinematic belongs to
the Finish segment. **v2 has no boss fight**, so it uses splits 1, 2, 3 and 7 only (see
[Game versions](#game-versions)).

**Start:** when the in-game timer starts, which happens when the Main scene loads after
you press *Play*.
**Reset (optional, off by default):** when you quit to the title screen. A run that
reached the credits is never reset automatically.

## Game versions

speedrun.com ranks **v2** separately from **v2a / v2b** (the *Version Range*
subcategory): v2 shipped with the boss fight's debug skip switched on, so the finale
starts as soon as you reach the arena (fixed in the v2a hotfix). The autosplitter tells
the builds apart by the game's `Assembly-CSharp.dll` and shows the result as *Game
Version* in its settings. One script covers all of them.

| Game version | Boss fight | Splits file |
|---|---|---|
| v2a, v2b (and v1) | yes | `Camel Camel - Any%.lss`: 7 segments |
| v2 | no, the finale starts on arrival | `Camel Camel - Any% (v2).lss`: 4 segments (Pickaxe, Trowel, Boss Arena, Finish) |

- Keep **separate splits files** for v2 and for v2a/v2b, so a v2 run never becomes a
  personal best in your v2a/v2b splits (or the other way round).
- A splits file **without the boss phase segments** works on every version. The boss
  phase splits are then not used, even while they are ticked in the settings.
- On **v2 with the 7-segment file**, the three boss phase segments are skipped
  automatically right after the Boss Arena split, and Finish still splits at the credits.

## Install

### Manual installation

1. Download [`CamelCamel.asl`](CamelCamel.asl) and the splits file for your game
   version from this repository or the release ZIP (empty segments, no times):
   [`Camel Camel - Any%.lss`](Camel%20Camel%20-%20Any%25.lss) (v2a/v2b, 7 segments) or
   [`Camel Camel - Any% (v2).lss`](Camel%20Camel%20-%20Any%25%20(v2).lss) (v2, 4 segments).
2. Make sure `asl-help` is in your `LiveSplit\Components` folder. If it isn't, download
   [asl-help](https://github.com/just-ero/asl-help/raw/9a17c5ec7108aba1fe1932358703f4e6adaa6b2c/lib/asl-help)
   (no file extension) and put it in `LiveSplit\Components`.
3. Open the splits file: right-click LiveSplit > **Open Splits > From File...**
4. Right-click LiveSplit > **Edit Layout... > + > Control > Scriptable Auto Splitter**,
   then double-click it and set *Script Path* to `CamelCamel.asl`.
5. Right-click LiveSplit > **Compare Against > Game Time**, then save the layout.
6. Start from the game's title screen and press **Play**. Attaching midway through a
   run does not auto-start LiveSplit or replay earlier splits.

### From LiveSplit's autosplitter list (pending review)

The autosplitter has been submitted to LiveSplit's community autosplitter list. Once it
is accepted: right-click LiveSplit > **Edit Splits...**, set *Game Name* to
`Camel Camel`, click **Activate**, and compare against **Game Time**. LiveSplit then
downloads the script and asl-help by itself. Until then, use the manual steps above.

Use only **one** copy of the autosplitter: if you activate it through Edit Splits,
remove the manually added Scriptable Auto Splitter from your layout.

## Settings

| Setting | Default | What it does |
|---|---|---|
| Pickaxe ... Finish | on | the seven splits above |
| Reset when you quit to the title screen | off | needs LiveSplit's own *Reset* box ticked too |
| Write a debug log | off | writes `CamelCamel.log` to the LiveSplit folder (capped at about 2 MB) |

Your splits file needs **one segment per enabled split, in the order above**. If you
turn a split off, delete its segment. The boss phase segments are the exception: a
splits file without all three of them works whether or not they are ticked.

## How it behaves

- It **only reads** the game's memory. It never writes to the game, injects anything,
  presses keys or uses the network. The only file it writes is the optional debug log.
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
  game files are not one of the known Windows builds (v1, v2, v2a, v2b). The script
  still tries, but splits may be missing. A known build shows its name instead.
- **v2: the run stays on "Boss Phase 1".** You are on 1.0.0 or older, which predates v2
  support. Update `CamelCamel.asl`, or use the 4-segment v2 splits file.
- **A split didn't fire.** Split by hand. The next autosplits keep working as long as
  LiveSplit is on the right segment. Please
  [open an issue](https://github.com/noblewaves/camel-camel-autosplitter/issues/new/choose)
  and attach your `CamelCamel.log`.




## Credits and license

Autosplitter by noblewaves. It uses [asl-help](https://github.com/just-ero/asl-help) by
Ero, which LiveSplit downloads separately; this repository does not include it.
Camel Camel is © Zaphe. This repository contains no game files or game code.

Licensed under the [MIT License](LICENSE).
