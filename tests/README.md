# Tests

`harness/` is a .NET 8 console app that compiles `CamelCamel.asl` the way LiveSplit's
ASL component does, using the same code template. It compiles twice: once as C# 5
(LiveSplit 1.8.x builds scripts with the .NET Framework compiler) and once with the
latest language version.

```sh
cd tests/harness
dotnet build -c Release -o out
dotnet out/asl-harness.dll compile  ../../CamelCamel.asl   # C# 5 + latest
dotnet out/asl-harness.dll fixtures ../../CamelCamel.asl   # 23 behaviour scenarios
```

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

They do not read or write any game process.

`live` mode drives the script against a running **disposable test copy** of the game
on Linux, using a class-info JSON for the asl-help stand-in. It can simulate pickups
and boss phases by writing that test copy's memory. Never point it at a copy you play
on.

`windows/CamelCamelWinCheck.cs` builds with the .NET Framework `csc.exe` on Windows and
uses an installed LiveSplit's own assemblies:

- `compile`: run LiveSplit's ASL compiler on the script.
- `makefiles`: write a splits file and a layout with LiveSplit's own savers.
- `run`: host the Scriptable Auto Splitter (with asl-help) in a hidden window and print
  every start, split and reset.
