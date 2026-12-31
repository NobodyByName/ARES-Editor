<div align="center">

<img src="docs/ares-logo.svg" alt="ARES logo" width="96">

# ARES-Editor

**Change everything your ARES server's content sets, from loot and ARCs to traders and quests, without touching a JSON file.**

[![License: GPL-3.0-or-later](https://img.shields.io/badge/license-GPL--3.0--or--later-blue)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](global.json)
[![Game: ARC Raiders](https://img.shields.io/badge/game-ARC%20Raiders-738456)](#requirements)
[![Chat on Fluxer](https://img.shields.io/badge/chat-Fluxer-4641d9)](https://fluxer.gg/8OkAz5OZ)

<img src="docs/screenshots/1-loot-map.png" alt="Loot map of Buried City in 3D, with a selected container, its chance and what it can hold" width="820">

[Features](#features) · [Status](#status) · [Getting started](#getting-started) · [Build from source](#build-from-source) · [More details](#more-details) · [Contributing](#contributing)

</div>

> [!NOTE]
> **Unofficial project.** ARES is independent and is not affiliated with, endorsed by or sponsored by
> Embark Studios. ARC Raiders and all related names and trademarks belong to their respective owners.
> ARES-Editor ships no game files: it reads the content and game data of your own server.

## Features

- **A tab for each part of the game:** loot, ARCs, the raid world, raiders, progression, the economy and quests. Items,
  skills, maps and quests show by name, and values in metres, percent and seconds. [All 38 tabs](#more-details).
- **Loot map in 3D:** every container and loose item of a map where it stands, how often it appears, and what it holds
  with the chance of each item. Click one to change it, or everything of its kind.
- **Spawn points from above:** drag ARC spawners around the map, with the roofs on or cut open.
- **Paint the timetable:** pick a map condition and click the hours it should run.
- **Trades, recipes and quests as cards:** what it costs on the left, what you get on the right.
- **Less typing:** fill in the experience levels from a curve, or add a bigger stash size with one click.
- **Your files stay yours:** only what you changed is saved, into the server's `my-changes/` folder. The shipped
  content is never touched, so server updates don't undo your work.

<table>
  <tr>
    <td width="33%"><img src="docs/screenshots/2-traders.png" alt="Traders tab with the offers of one trader as cards"></td>
    <td width="33%"><img src="docs/screenshots/3-map-conditions.png" alt="Map conditions tab with today's timetable of each map"></td>
    <td width="33%"><img src="docs/screenshots/4-spawn-points.png" alt="Spawn points tab with Buried City from above and its ARC spawners"></td>
  </tr>
  <tr>
    <td align="center">Traders</td>
    <td align="center">Map conditions</td>
    <td align="center">Spawn points</td>
  </tr>
</table>

## Status

| Area | State |
| --- | --- |
| Linux | ✅ Runs; every tab opens and all seven maps show in 3D |
| Windows | ✅ Runs; starts and edits a server's files without errors |
| Saving | ✅ ARES-Server loads what the editor saves. ⚠️ Not every setting has been tried in a live raid |
| Quests | ⚠️ Changes the goals, rewards, texts and order of quests that exist; it can't make new ones |
| Plugins | ⚠️ Changes made by server plugins don't show |

> [!TIP]
> **Help wanted:** if you run an ARES server, on Linux or Windows, tell us what works and what doesn't in the
> [Fluxer server](https://fluxer.gg/8OkAz5OZ).

## Getting started

### Requirements

- An [ARES-Server](https://github.com/NobodyByName/ARES-Server) install: the folder ARES-Host runs in, with its
  `content/` folder.
- That server's game data, [extracted with ARES-GameDataExtract](https://github.com/NobodyByName/ARES-Server/blob/main/docs/game-data.md#game-data).
- Linux: WebKitGTK 4.1 (`webkit2gtk-4.1` or `libwebkit2gtk-4.1-0`). If it is missing, the editor says which package to
  install.
- Windows: the Microsoft Edge WebView2 Runtime (included in current Windows 10 and 11). If it is missing, the editor
  offers the download page.

### Download

Get the latest build from [Releases](https://github.com/NobodyByName/ARES-Editor/releases). Every build is a
pre-release for now. What changed in each release is in [CHANGELOG.md](CHANGELOG.md).

- Linux: `ARES-Editor-x86_64.AppImage` (make it executable and run it), or the `linux-x64.tar.gz`
  (extract and run `ARES-Editor`).
- Windows: extract the `win-x64.zip` and run `ARES-Editor.exe`.

The editor does not update itself; download a new version the same way.

Each release lists SHA-256 checksums in `SHA256SUMS.txt` and has a GitHub build attestation
(`gh attestation verify <file> --repo NobodyByName/ARES-Editor`).

### Edit your server

1. Run the editor ([Download](#download), or [Build from source](#build-from-source)).
2. **Open server…** and pick the folder ARES-Host runs in. The editor finds the content, your changes and the game data
   the way ARES-Host does; **Folders…** sets them by hand.
3. Change what you like, then **Save**.
4. Restart ARES-Host: it reads the content when it starts.

To undo a change, set the shipped value again and save: it leaves your file.

## Build from source

Needs the .NET 10 SDK (version pinned in `global.json`).

```sh
dotnet build ARES-Editor.slnx
dotnet run --project src/Ares.Editor.App
```

## More details

<details>
<summary><b>What each tab changes</b></summary>

| Group | Tabs |
| --- | --- |
| 🎁 Loot | Loot map, Loot tables, Spawn chances, ARC drops, Breach extras |
| 🤖 ARCs | Bestiary, Spawn points, Population, Armor & impacts, Hiding spots |
| 🌩️ Raid world | Map conditions, World events |
| 🧥 Raiders | Health & damage, Experience, Skill tree, Loadout, Free loadout, Starter cosmetics, Gadgets & skills |
| 🏆 Progression | Reward Passes, Projects, Outpost, Live events, Trials |
| 🛒 Economy | Traders, Store, Nomadic Envoy, Workshop recipes, Workshop stations, Field crafting, Recycling, Repairs, Upgrades, Scrappy, Stash, Unlocks |
| 📜 Story | Quests |

The **Overview** tab links to all of them, and shows content files no other tab knows. The hints on fields come from
ARES-Server's [content file guides](https://github.com/NobodyByName/ARES-Server/blob/main/docs/content-files/README.md).

</details>

<details>
<summary><b>How saving works</b></summary>

The editor writes only what differs from the shipped files into `my-changes/`, in the form ARES-Server's
[my-changes guide](https://github.com/NobodyByName/ARES-Server/blob/main/docs/content-files/my-changes.md) describes.
The files keep their own ids and units; names, metres and percent are only how the editor shows them.

Saving refuses to overwrite a file that changed on disk since the editor read it. The order of shipped entries can't be
changed this way.

</details>

<details>
<summary><b>What the loot map shows</b></summary>

- **Containers** are points in the colour of their chance, kind or origin. **Loose items** are small diamonds; those on
  nature (trees, rocks) are hidden until you turn them on with the buttons over the map.
- **Loot limits** are the zones that cap how many places inside them get loot. Opening one shows its caps and how many
  places each covers; a selected container lists the limits it is under.
- **The map itself** is drawn from its collision file, with the doors closed, the bridges flat, the ice walls whole and
  the lifts down. Without that file only the containers show.
- **Contents profiles** change what one kind of container or loose item holds: keep only some items, make items more or
  less likely, add new ones, and set the number of stacks. What a profile leaves out comes from the kind above it, shown
  greyed with where it comes from.

</details>

<details>
<summary><b>How the contents are worked out</b></summary>

For a selected container or loose item, the editor draws the contents 10,000 times with a port of the server's own roll,
from the values on screen, saved or not. It shows the rule or pool it draws from, the number of stacks, and the chance of
each item. What the server would refuse shows as a warning there.

</details>

<details>
<summary><b>Where the editor looks and what it keeps</b></summary>

In the server folder it reads `content-dir`, `my-changes-dir` and `game-data-dir` from `ares-host.conf` (relative paths
are relative to that file), else it uses `content`, `my-changes` and `gamedata` next to it. It never writes to the content
or the game data.

It remembers the last folders in its own `settings.json`: `~/.config/ARES-Editor` on Linux (`XDG_CONFIG_HOME` overrides
the base) or `%APPDATA%\ARES-Editor` on Windows.

</details>

<details>
<summary><b>Project layout and versions</b></summary>

| Path | What it is |
| --- | --- |
| `src/Ares.Editor.Core` | Content files, game data, map geometry, loot matching and rolls |
| `src/Ares.Editor.App` | Photino.Blazor desktop UI with a three.js map (`ARES-Editor` executable) |
| `tests/Ares.Editor.Core.Tests` | Unit tests |
| `tools/build-field-guide.mjs` | Writes the hints on fields again from ARES-Server's docs |
| `tools/Ares.Editor.Release` | Release helper: the reproducible Windows zip |

ARES-Editor shares no code with ARES-Server; it depends on it only through its file formats.

Versions are release dates with a counter, `YYYYMMDDNN` (for example `2026110201`), and show in the window's title.
Every push to `main` is a release: the release workflow picks the next version and tags it, and builds from source show
`dev`. `tools/package.sh` makes the release packages.

</details>

## ARES repositories

| Repository | What it is |
| --- | --- |
| [ARES-Server](https://github.com/NobodyByName/ARES-Server) | ARES-Host (sign-in, main menu, matchmaking) and ARES-Raid (runs the raid) |
| [ARES-Launcher](https://github.com/NobodyByName/ARES-Launcher) | Player app: adds servers, signs in and starts the unmodified game |
| **ARES-Editor** | This operator tool |

## Contributing

Contributions are welcome, from people and AI agents alike. Start with [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[GPL-3.0-or-later](LICENSE). Third-party material keeps its own licenses and notices
([THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)).
