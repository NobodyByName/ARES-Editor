# Changelog

What changed for operators in each ARES-Editor release, newest first. Versions are release dates with a counter
(`YYYYMMDDNN`). Downloads are on the [Releases](https://github.com/NobodyByName/ARES-Editor/releases) page.

## Unreleased

### Fixed

- **Slot counts of the stash and the loadout can't be changed any more.** The game knows how many slots each container has
  and shows a stash with any other number empty. Nothing was deleted: press "Back to" in the Stash tab (or at the container
  in the Loadout tab), save and restart ARES-Host, and the items show again.
- "Bigger size" only offers containers whose real size is known. The normal stash already uses all of them. If you added
  one to it before, remove it with 🗑: ARES-Host refuses it now, and accounts that bought it get the largest size left.

## 2026122801

The first packaged release of ARES-Editor. Until now you had to build it yourself.

### Added

- **A tab for everything in `content/`:** loot, ARCs, the raid world, raiders, the economy and quests. Items, skills,
  maps and quests show by name, and values in metres, percent and seconds.
- **Loot map in 3D:** the containers and loose items of each map, how often they appear, and what they hold with the
  chance of each item.
- **Spawn points:** drag ARC spawners on a map seen from above, with the roofs on or cut open.
- **Map conditions:** paint which condition runs at which hour.
- **Experience levels from a curve**, and bigger stash sizes with one click.

### Changed

- The editor saves only what you changed, into the server's `my-changes/` folder. The shipped content files are never
  touched, so server updates don't undo your work.

### Good to know

- Restart ARES-Host after saving: it reads the content when it starts.
- Not every setting has been tried in a live raid yet, and the Windows version has not been tested yet.
