using Ares.Editor.App.Tabs;

namespace Ares.Editor.App.Studio;

/// <summary>Every tab of the editor. Together they cover every file of the content folder.</summary>
public static class StudioTabs
{
    private const string Loot = "Loot";
    private const string Arcs = "ARCs";
    private const string World = "Raid world";
    private const string Raiders = "Raiders";
    private const string Progression = "Progression";
    private const string Economy = "Economy";
    private const string Story = "Story";

    /// <summary>The key of the 3D loot map.</summary>
    public const string LootMap = "loot-map";

    /// <summary>The tabs, in order.</summary>
    public static IReadOnlyList<StudioTab> All { get; } =
    [
        new("home", string.Empty, "🏠", "Overview", "Everything at a glance", [], typeof(OverviewTab)),

        new(LootMap, Loot, "🗺️", "Loot map", "Every container of a map in 3D", ["loot-rules.json", "loot-spawn.json", "loot-contents.json"], typeof(LootMapTab)),
        new("loot-tables", Loot, "🎁", "Loot tables", "What containers hold", ["loot-contents.json"], typeof(LootTablesTab)),
        new("loot-spawn", Loot, "🎲", "Spawn chances", "How often containers and loose items appear", ["loot-spawn.json", "loot-rules.json"], typeof(LootSpawnTab)),
        new("arc-loot", Loot, "🦾", "ARC drops", "What destroyed ARCs leave", ["arc-loot.json"], typeof(ArcLootTab)),
        new("breach", Loot, "🚪", "Breach extras", "What the skill A Little Extra gives", ["breach-items.json"], typeof(FilesTab)),

        new("arcs", Arcs, "🤖", "Bestiary", "How each ARC moves, senses and fights", ["arcs/"], typeof(BestiaryTab)),
        new("spawners", Arcs, "📍", "Spawn points", "Where ARCs appear on each map", ["maps/"], typeof(SpawnersTab)),
        new("population", Arcs, "📈", "Population", "How many ARCs a raid holds, and when", ["arc-population.json"], typeof(PopulationTab)),
        new("damage", Arcs, "🛡️", "Armor & impacts", "What hurts which part, and how hard bullets push", ["arc-damage.json", "bullet-impacts.json"], typeof(DamageTab)),
        new("hiding", Arcs, "🌿", "Hiding spots", "Which plants hide a raider", ["visibility-blockers.json"], typeof(HidingTab)),

        new("conditions", World, "🌩️", "Map conditions", "What runs on which map, hour by hour", ["map-conditions.json"], typeof(ConditionsTab)),
        new("events", World, "🛰️", "World events", "Probes, beacons, bunker, extraction and more",
            ["arc-probes.json", "landed-extractors.json", "hidden-bunker.json", "emperor-beacons.json", "extraction-capsules.json", "flash-freezes.json", "distant-landings.json", "bridges.json"], typeof(FilesTab)),

        new("health", Raiders, "❤️", "Health & damage", "How raiders take damage and go down", ["player-damage.json"], typeof(HealthTab)),
        new("experience", Raiders, "⭐", "Experience", "Levels, and what earns XP", ["experience.json"], typeof(ExperienceTab)),
        new("skills", Raiders, "🌳", "Skill tree", "Skills, levels and what they need", ["skill-tree.json"], typeof(SkillTreeTab)),
        new("loadout", Raiders, "🧥", "Loadout", "A raider's slots, what fits, and what survives death", ["loadout.json", "player-damage.json"], typeof(LoadoutTab)),
        new("free-loadout", Raiders, "🎒", "Free loadout", "The kits a free loadout rolls", ["free-loadout.json"], typeof(FreeLoadoutTab)),
        new("cosmetics", Raiders, "👕", "Starter cosmetics", "What new raiders own and wear", ["cosmetics-seed.json"], typeof(CosmeticsTab)),
        new("gadgets", Raiders, "🧰", "Gadgets & skills", "Mines, hooks, flares, carrying, augments",
            ["mines.json", "grappling-hook.json", "carrying.json", "downed-flare.json", "bull-rush.json", "augment-skills.json"], typeof(FilesTab)),

        new("reward-passes", Progression, "🎫", "Reward Passes", "What each level takes and gives, and when a pass is open", ["reward-passes.json"], typeof(RewardPassesTab)),
        new("projects", Progression, "🏛️", "Projects", "Steps, what they ask for, rewards and texts", ["projects.json", "project-texts.json"], typeof(ProjectsTab)),
        new("outpost", Progression, "🏕️", "Outpost", "Rooms, furniture and moving in", ["outpost.json", "outpost-offers.json"], typeof(OutpostTab)),
        new("live-events", Progression, "🎉", "Live events", "When each is on, with its Reward Passes and projects", ["events.json"], typeof(EventsTab)),
        new("trials", Progression, "🏅", "Trials", "The five of each week, their stars, ranks and seasons", ["trials.json", "trial-texts.json"], typeof(TrialsTab)),

        new("traders", Economy, "🛒", "Traders", "What each trader sells, and for what", ["trader-offers.json"], typeof(TradersTab)),
        new("store", Economy, "🛍️", "Store", "Products, bundles, prices and pages", ["store.json", "store-texts.json"], typeof(StoreTab)),
        new("envoys", Economy, "🎪", "Nomadic Envoy", "The offers of each week", ["envoy-offers.json"], typeof(EnvoysTab)),
        new("recipes", Economy, "🔨", "Workshop recipes", "What each station crafts", ["workshop-offers.json"], typeof(RecipesTab)),
        new("stations", Economy, "🏗️", "Workshop stations", "Stations, their levels and upgrade costs", ["workshop.json"], typeof(StationsTab)),
        new("field-crafting", Economy, "⛺", "Field crafting", "Recipes a raider can craft in a raid", ["field-crafting.json"], typeof(FieldCraftingTab)),
        new("recycling", Economy, "♻️", "Recycling", "What items break down into", ["item-recycling.json", "field-salvage.json"], typeof(RecyclingTab)),
        new("repairs", Economy, "🔧", "Repairs", "What repairs cost and restore", ["item-repairs.json"], typeof(RepairsTab)),
        new("upgrades", Economy, "⬆️", "Upgrades", "Upgrade paths, costs and quality levels", ["item-upgrades.json", "item-quality-levels.json"], typeof(UpgradesTab)),
        new("scrappy", Economy, "🐓", "Scrappy", "What he finds and eats", ["scrappy.json"], typeof(ScrappyTab)),
        new("stash", Economy, "📦", "Stash", "Stash sizes and their price", ["stash.json"], typeof(StashTab)),
        new("unlocks", Economy, "🔓", "Unlocks", "Learned recipes and other hidden unlock items", ["recipe-unlocks.json", "unlock-items.json"], typeof(UnlocksTab)),

        new("quests", Story, "📜", "Quests", "Goals, texts, rewards and order", ["quests.json", "quest-texts.json"], typeof(QuestsTab)),
    ];

    /// <summary>The tab that shows a file best: the one with the fewest files that edits it.</summary>
    /// <param name="file">The file's name.</param>
    /// <returns>The tab, or null.</returns>
    public static StudioTab? Of(string file) => All.Where(tab => tab.Key != LootMap && tab.Edits(file)).MinBy(tab => tab.Files.Length);
}
