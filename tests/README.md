# Tests

`harness/` is a .NET 8 console app that compiles `CamelCamel.asl` the way LiveSplit's
ASL component does, using the same code template. It compiles twice: once as C# 5
(LiveSplit 1.8.x builds scripts with the .NET Framework compiler) and once with the
latest language version.

```sh
cd tests/harness
dotnet build -c Release -o out
dotnet out/asl-harness.dll compile  ../../CamelCamel.asl   # C# 5 + latest
dotnet out/asl-harness.dll fixtures ../../CamelCamel.asl   # 24 behaviour scenarios
```

The same two commands run on every push and pull request
(`.github/workflows/tests.yml`).

The fixture scenarios run the script's real actions in LiveSplit's order (update, then
gameTime, reset and split, or start) against a scripted game model. They cover:

- the normal seven-split run
- duplicates and arena reloads
- unreadable memory
- partial item discovery
- pause
- manual split, skip and undo
- title reset on and off
- process restart
- attaching mid-run
- disabled splits
- segment-count warnings
- Game Time matching the game's own millisecond display

They do not touch any game process.

`live` mode drives the script against a running copy of the game's Linux build, using
a class-info JSON for the asl-help stand-in. Like the autosplitter, it only reads the
game's memory. Its optional command file can split, skip, undo, reset or start the
emulated LiveSplit timer by hand.

`windows/CamelCamelWinCheck.cs` builds with the .NET Framework `csc.exe` on Windows and
uses an installed LiveSplit's own assemblies:

- `compile`: run LiveSplit's ASL compiler on the script.
- `makefiles`: write a splits file and a layout with LiveSplit's own savers.
- `run`: host the Scriptable Auto Splitter (with asl-help) in a hidden window and print
  every start, split and reset. An optional last argument starts the timer by hand
  after that many seconds.
