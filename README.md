# Camel Camel LiveSplit Autosplitter

[![tests](https://github.com/noblewaves/camel-camel-autosplitter/actions/workflows/tests.yml/badge.svg)](https://github.com/noblewaves/camel-camel-autosplitter/actions/workflows/tests.yml)

Load-free **in-game time**, **auto start** and **autosplits** for
[Camel Camel](https://www.speedrun.com/Camel_Camel) on Windows.

| | |
|---|---|
| Game | [Camel Camel](https://zaphe.itch.io/camel-camel) by Zaphe |
| Supported builds | **v2, v2a and v2b, Windows**  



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





## Credits and license

Autosplitter by noblewaves. It uses [asl-help](https://github.com/just-ero/asl-help) by
Ero, which LiveSplit downloads separately; this repository does not include it.
Camel Camel is © Zaphe. This repository contains no game files or game code.

Licensed under the [MIT License](LICENSE).
