# Releasing a new version

1. Run the tests (see `tests/README.md`): `compile` must pass for C# 5 and latest, and
   all `fixtures` scenarios must pass.
2. For changes that affect splitting, do a natural validation run on Windows (see the
   checklist in `docs/VALIDATION.md`).
3. Bump the version in `CamelCamel.asl` (header line and `vars.ScriptVersion`) and add a
   `CHANGELOG.md` entry.
4. Build `CamelCamel-Autosplitter-<version>.zip` with `CamelCamel.asl`,
   `Camel Camel - Any%.lss`, `Camel Camel - Any% (v2).lss`, `README.md`, `LICENSE`,
   `CHANGELOG.md` and a `SHA256SUMS.txt` for those files.

New game build: hash its `Camel Camel_Data\Managed\Assembly-CSharp.dll` (SHA-256,
upper case), compare the classes the script reads and the Main/Arena scene data with a
known build, then add it to `vars.SupportedBuilds` (and to `vars.NoBossFight` if its
boss fight is skipped).
5. Create a GitHub release `v<version>` from `main`, attach the ZIP and a
   `SHA256SUMS.txt` for the ZIP.

LiveSplit's autosplitter list points at `CamelCamel.asl` on the `main` branch (see
`docs/LiveSplit.AutoSplitters-entry.xml`), so runners who activate the autosplitter
through LiveSplit get whatever is on `main`. Only merge tested changes to `main`.
Keep asl-help pinned to the tested commit (`9a17c5e`).
