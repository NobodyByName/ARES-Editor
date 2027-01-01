// Collects what each content field means from ARES-Server's docs into the editor's tooltips.
//   node tools/build-field-guide.mjs [path to ARES-Server]
// Writes src/Ares.Editor.Core/Fields/field-guide.json. Run it when the docs of the content files change.
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = dirname(dirname(fileURLToPath(import.meta.url)));
const docs = join(process.argv[2] ?? join(root, '..', 'ARES-Server'), 'docs', 'content-files');

// Which sections of which guide describe a file; for ARC files, a part of the file. No sections: the whole guide.
const sources = {
  'arcs:movement': ['arc-movement', ['Movement', 'Idle flight', 'Alert and combat', 'Flying', 'Fighting', 'Finding a point with a view', 'Looking around and searching', 'Pathing', 'Contact with other ARCs', 'Physics', 'Reaction to hits', 'Body', 'Controller', 'Thrusters']],
  'arcs:rolling': ['arc-movement', ['Rolling', 'Speed', 'Rolling like a wheel', 'Where it goes', 'Its body', 'Contact with other ARCs']],
  'arcs:crawling': ['arc-movement', ['Crawling', 'Shooting and hiding', 'Where it goes', 'Contact with other ARCs']],
  'arcs:walking': ['arc-movement', ['Walking', 'Near its target', 'Where it goes', 'Shooting and hiding']],
  'arcs:standing': ['arc-movement', ['Standing']],
  'arcs:awareness': ['arc-awareness', null],
  'arcs:shooting': ['arc-combat', ['Shooting']],
  'arcs:flame': ['arc-combat', ['Flamethrower']],
  'arcs:selfDestruct': ['arc-combat', ['Self-destruct']],
  'arcs:ram': ['arc-combat', ['Charging']],
  'arcs:shrapnel': ['arc-combat', ['Shrapnel']],
  'arcs:barrage': ['arc-combat', ['Barrage']],
  'arcs:shotgun': ['arc-combat', ['Shotgun']],
  'arcs:bodyHits': ['arc-combat', ['Walking into players']],
  'arcs:throwOff': ['arc-combat', ['Throwing players off']],
  'arcs:pounce': ['arc-combat', ['Jumping at players']],
  'arcs:shockwaves': ['arc-combat', ['Shockwaves and long jumps']],
  'arcs:jump': ['arc-combat', ['Shockwaves and long jumps']],
  'arcs:lasers': ['arc-combat', ['Lasers']],
  'arcs:shield': ['arc-combat', ['Shield']],
  'arcs:stomp': ['arc-combat', ['Stomping']],
  'arcs:trample': ['arc-combat', ['Trampling']],
  'arcs:reinforcement': ['arc-combat', ['Calling others in']],
  'arcs:backup': ['arc-combat', ['Calling others in']],
  'arcs:staggers': ['arc-combat', ['Staggering']],
  'arcs:damage': ['arc-combat', ['Damage to ARCs']],
  'arc-damage.json': ['arc-combat', ['Damage to ARCs']],
  'bullet-impacts.json': ['arc-combat', ['Bullet force']],
  'maps': ['arc-movement', ['Spawners']],
  'visibility-blockers.json': ['arc-awareness', ['Bushes and tree canopies']],
  'arc-population.json': ['arc-population', null],
  'arc-probes.json': ['arc-probes', null],
  'bridges.json': ['bridges', null],
  'distant-landings.json': ['distant-landings', null],
  'emperor-beacons.json': ['emperor-beacons', null],
  'extraction-capsules.json': ['extraction-capsules', null],
  'flash-freezes.json': ['flash-freezes', null],
  'hidden-bunker.json': ['hidden-bunker', null],
  'landed-extractors.json': ['landed-extractors', null],
  'map-conditions.json': ['map-conditions', null],
  'arc-loot.json': ['loot', ['Destroyed ARCs']],
  'breach-items.json': ['loot', ['Breaches']],
  'loot-spawn.json': ['loot', null],
  'loot-contents.json': ['loot', null],
  'loot-rules.json': ['loot', null],
  'player-damage.json': ['players', ['Damage and death']],
  'experience.json': ['players', ['Experience']],
  'skill-tree.json': ['players', ['Skill tree']],
  'cosmetics-seed.json': ['players', ['Starting cosmetics']],
  'downed-flare.json': ['players', ['Downed flare']],
  'carrying.json': ['players', ['Carried objects']],
  'mines.json': ['players', ['Mines and traps']],
  'bull-rush.json': ['players', ['Bull Rush']],
  'augment-skills.json': ['players', ['Augment skills']],
  'grappling-hook.json': ['players', ['Grappling Hook']],
  'free-loadout.json': ['stash-and-traders', ['Free loadout']],
  'trader-offers.json': ['stash-and-traders', ['Trader offers']],
  'envoy-offers.json': ['stash-and-traders', ['Trader offers', 'Nomadic Envoys']],
  'workshop.json': ['workshop', ['Stations']],
  'workshop-offers.json': ['workshop', ['Recipes']],
  'field-crafting.json': ['workshop', ['Crafting in a raid', 'Recipes']],
  'field-salvage.json': ['workshop', ['Recycling in a raid']],
  'item-upgrades.json': ['workshop', ['Item upgrades']],
  'scrappy.json': ['workshop', ['Scrappy']],
  'quests.json': ['quests', ['Quests', 'Goals']],
  'reward-passes.json': ['reward-passes', null],
  'projects.json': ['projects', null],
  'trials.json': ['trials', null],
  'events.json': ['events', null],
  'store.json': ['store', null],
  'outpost.json': ['outpost', ['Fields']],
  'outpost-offers.json': ['workshop', ['Recipes']],
};

const plain = text => text
  .replace(/\[([^\]]+)\]\([^)]*\)/g, '$1')
  .replace(/^`true`:\s*/, 'On: ').replace(/`true`: /g, 'On: ').replace(/`false`: /g, 'Off: ')
  .replace(/^`false` /, 'Off: ')
  // The editor shows metres and seconds next to the values, and dates as dates.
  .replace(/,? in centimetres/g, '').replace(/, in Unix seconds/g, '').replace(/ Dates are in Unix seconds\./g, '').replace(/ \(cm\/s²?\)/g, '')
  .replace(/[`*]/g, '').replace(/\s+/g, ' ').trim();

const names = cell => [...cell.matchAll(/`([^`]+)`/g)].map(match => match[1].replace(/\[\]/g, '').replace(/\.….?/g, '.').replace(/\.\./g, '.'))
  .filter(name => /^[A-Za-z][\w.]*$/.test(name));

function readGuide(name) {
  const rows = [];
  let heading = '';
  let context = '';
  let table = null;
  for (const line of readFileSync(join(docs, `${name}.md`), 'utf8').split('\n')) {
    if (line.startsWith('#')) {
      heading = line.replace(/^#+\s*/, '');
      context = '';
      table = null;
    } else if (!line.startsWith('|')) {
      table = null;
      // The part a table is about is the first name in the text above it.
      const about = names(line).filter(value => !value.endsWith('.json'));
      if (line.trim() !== '') context = about[0] ?? context;
    } else {
      const cells = line.replace(/^\||\|$/g, '').split(/(?<!\\)\|/).map(cell => cell.trim());
      if (table === null) {
        table = names(cells[0])[0] ?? context;
      } else if (!/^-+$/.test(cells[0])) {
        for (const field of names(cells[0])) rows.push({ heading, row: [table, field, plain(cells.slice(1).join(' · '))] });
      }
    }
  }
  return rows;
}

const guides = new Map();
const result = {};
for (const [file, [guide, headings]] of Object.entries(sources)) {
  if (!guides.has(guide)) guides.set(guide, readGuide(guide));
  const rows = guides.get(guide).filter(row => headings === null || headings.includes(row.heading)).map(row => row.row);
  if (rows.length === 0) console.warn(`${file}: ${guide}.md has no fields under ${headings?.join(', ')}`);
  result[file] = rows;
}

const text = '{\n' + Object.entries(result).map(([file, rows]) =>
  `  ${JSON.stringify(file)}: [\n${rows.map(row => '    ' + JSON.stringify(row)).join(',\n')}\n  ]`).join(',\n') + '\n}\n';
writeFileSync(join(root, 'src/Ares.Editor.Core/Fields/field-guide.json'), text);
console.log(`${Object.values(result).flat().length} fields of ${Object.keys(result).length} files`);
