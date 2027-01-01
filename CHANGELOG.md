# Changelog

What changed for operators in each ARES-Editor release, newest first. Versions are release dates with a counter
(`YYYYMMDDNN`). Downloads are on the [Releases](https://github.com/NobodyByName/ARES-Editor/releases) page.

## Unreleased

### Added

- **Reward Passes:** when each pass is open, the points of its levels, and what they give to everybody and with the Premium
  Pass. Add and remove levels; an outfit comes with its colours and parts.
- **Projects:** their dates, texts in every language, steps, quests and rewards. Add steps, or start a new project from a
  copy.
- **Outpost:** what rooms, furniture and designs cost, what each room opens, and what stands in the first room.
- **Store:** products, bundles and their prices, the rows of each page with their titles, and until when something is sold.
  One switch also sells the packs of Raider Tokens, for coins.
- **Live events:** switch one on or off, or give it dates, and say which Reward Passes and projects belong to it. Their own
  tabs say when an event decides instead of their dates.
- **Trials:** which ones each week has, what they ask for, the points for their stars, what stars give, the ranks and their
  rewards, and the texts in every language. Search all 295, exchange two between weeks, and add weeks or a season at the end.
- Emotes, weapon skins, furniture and what players learn show by name, the parts of an outfit by the outfit's name, and the
  ARCs and groups that quests ask for ("Any ARC", "Heavy ammo weapons") by theirs.
- **Weapons in containers:** what special containers and the bonus stack draw can have a durability, and bring each weapon's
  own ammo in a slot of its own. "What's inside" counts those weapons and their ammo too. Needs an ARES-Server that knows
  these settings; an older one doesn't start with them.

### Fixed

- Your changes to the files of the Reward Passes, projects, the Outpost, stencils, feats and the Codex are read entry by
  entry, as ARES-Host does. Before, a file that changed one entry seemed to take out all others.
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
