# Publishing checklist

The repository is ready to publish as-is. Nothing in it is specific to one PC.

1. **GitHub repository.** Create a public repository named `camel-camel-autosplitter`
   under the `noblewaves` account and push the `main` branch. The URLs in
   `docs/LiveSplit.AutoSplitters-entry.xml` assume that name and branch; change them
   there if you use a different name.
2. **Release.** Draft a GitHub release `v1.0.0-rc.1`, mark it as a pre-release, and
   attach `CamelCamel-Autosplitter-1.0.0-rc.1.zip` with its `SHA256SUMS.txt`.
3. **LiveSplit's autosplitter list.** Fork
   [LiveSplit/LiveSplit.AutoSplitters](https://github.com/LiveSplit/LiveSplit.AutoSplitters),
   add the block from `docs/LiveSplit.AutoSplitters-entry.xml` to
   `LiveSplit.AutoSplitters.xml` (entries are alphabetical by game name), and open a pull
   request. The game name must match speedrun.com exactly: `Camel Camel`. After it is
   merged, any runner can use *Edit Splits > Activate*.
4. **speedrun.com.** Ask a moderator of
   [speedrun.com/Camel_Camel](https://www.speedrun.com/Camel_Camel) to add the repository
   (or the ZIP) under *Resources*. The board's default timing is in-game time, which is
   what this autosplitter puts in Game Time.
5. **After the first complete natural run** with the debug log on: if all seven splits
   fired correctly, change the version to `1.0.0` in `CamelCamel.asl` (header and
   `vars.ScriptVersion`) and in `CHANGELOG.md`, and publish a normal release.

Keep `docs/LiveSplit.AutoSplitters-entry.xml` pinned to the asl-help commit that was
tested (`9a17c5e`), the same pin most entries in LiveSplit's list use.
