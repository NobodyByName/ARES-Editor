# Contributing to ARES-Editor

Contributions from people and AI coding agents are welcome. This file is the entry point for both;
every rule below applies to both. Read the [README](README.md) first.

## Boundaries

- ARES-Editor shares no code with ARES-Server. It depends on it only through its file formats: the content files, the
  `my-changes/` folder and the game data ARES-GameDataExtract writes.
- It never writes to a server's `content/` folder or game data. Changes go into `my-changes/`, and only what differs
  from the shipped files.
- Do not add game files, extracted assets or other raw game data, to the sources or to the tests. The editor shows
  things with emoji and with what it reads from the operator's own server.
- What mirrors the server has to give the server's results. When the server's side changes, change these with it:

  | Here | In ARES-Server |
  | --- | --- |
  | `Matching/ContainerContentRolls` | `LootContentRolls` |
  | `Matching/LooseItemRolls` | `LooseItemRolls` |
  | `Content/Files` (what saving writes) | The merge of `my-changes/`, described in `docs/content-files/my-changes.md` |
  | The reader of `<map>.collision` (`ARESCOLL`, version 4) | `Ares.Common.Maps.MapCollisionFile` |
  | `Names/QuestGroups` | `Ares.Structs.Game.World.QuestGroups` |

- The hints on fields come from ARES-Server's `docs/content-files/`. After those change, write them again with
  `node tools/build-field-guide.mjs`.

## Workflow

1. For larger changes, open an issue first to agree on the approach.
2. Fork the repository and work on a branch with focused commits.
3. Run the checks below; all of them must pass.
4. If operators will notice the change, add a line for it under `## Unreleased` in [CHANGELOG.md](CHANGELOG.md)
   (`### Added`, `### Changed` or `### Fixed`), written for operators rather than developers.
5. Open a pull request against `dev` that says what changed and how you tested it, with a screenshot when it changes
   what people see.

## Commit messages

Commits follow [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/), with the
[type's emoji](https://gist.github.com/parmentf/359667bf23e08a1bd8241fbf47ecdef0) before the description:

```text
feat(map): ✨ Show the loot placement limiters
```

| Type | Emoji | For |
| --- | --- | --- |
| `feat` | ✨ | A new feature |
| `fix` | 🐛 | A bug fix |
| `docs` | 📚 | Documentation only |
| `style` | 💎 | Formatting, no change in behavior |
| `refactor` | 🔨 | Restructured code, neither a feature nor a fix |
| `perf` | 🚀 | Better performance |
| `test` | 🚨 | Tests only |
| `build` | 📦 | Build system or dependencies |
| `ci` | 👷 | CI workflows |
| `chore` | 🔧 | Anything else |

The scope is optional: the area of the editor, such as `map` or `content`. Mark a breaking change with `!` before the
colon, a `BREAKING CHANGE:` footer, or both.

Turn on the hook that checks each message as you commit, once per clone (CI checks them too):

```sh
git config core.hooksPath .githooks
```

## Checks

```sh
dotnet build ARES-Editor.slnx
dotnet format whitespace ARES-Editor.slnx --verify-no-changes
dotnet test --solution ARES-Editor.slnx
```

Some tests read real data and are skipped without it: ARES-Server's `content/` next to this repository (or the folder
`ARES_CONTENT_DIR` names), and the extracted game data folder `ARES_GAMEDATA_DIR` names.

Code style is defined in `.editorconfig` (dotnet/runtime conventions; explicit types instead of `var`) and enforced at
build time; warnings are errors. Fix the code instead of suppressing warnings. ReSharper's inspections, the ones Rider
shows, must report nothing either, hints included.

## Releases

Every push to `main` is a pre-release. Its notes are the `## Unreleased` section of [CHANGELOG.md](CHANGELOG.md)
(`tools/release-notes.sh` prints them), and a push with an empty section fails before anything is packaged. After a
release, rename that section to the released version on `dev` and start a new empty `## Unreleased`. Linux packages
are built on Linux and the Windows zip on Windows (`tools/package.sh` in Git Bash), each twice from two checkouts that
must give identical packages.

## Reporting issues

Include:

- the version or commit of ARES-Editor and ARES-Server, and your platform;
- the tab and what you did, what happened and what you expected;
- the file in `my-changes/` it is about, when saving is the problem.

Never post `ares-host.conf` or key files: they can hold secrets.

## License

By contributing, you agree that your contributions are licensed under the GNU General Public License, version 3 or (at
your option) any later version (`GPL-3.0-or-later`), like the rest of this repository.
