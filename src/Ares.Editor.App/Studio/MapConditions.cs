using Ares.Editor.Core.Names;

namespace Ares.Editor.App.Studio;

/// <summary>A map condition as players know it.</summary>
/// <param name="Key">Its name in the content files.</param>
/// <param name="Name">Its name in the game's menu.</param>
/// <param name="Icon">An emoji.</param>
/// <param name="Color">A colour.</param>
public sealed record MapCondition(string Key, string Name, string Icon, string Color);

/// <summary>The map conditions of the game.</summary>
public static class MapConditions
{
    /// <summary>All of them.</summary>
    public static IReadOnlyList<MapCondition> All { get; } =
    [
        new("NightRaid", "Night Raid", "🌙", "#5a6fd8"),
        new("ElectromagneticStorm", "Electromagnetic Storm", "⚡", "#b07cff"),
        new("WindStorm", "Hurricane", "🌪️", "#7d93a8"),
        new("Frostbite", "Cold Snap", "🥶", "#6fc7e8"),
        new("Blizzard", "Snowblind", "🌨️", "#a9d6e5"),
        new("Harvester", "Harvester", "🛸", "#e2674a"),
        new("Spearmint", "Matriarch", "👑", "#d9485f"),
        new("Frigate", "ARC Frigate", "🚢", "#c0504d"),
        new("Extractor", "Close Scrutiny", "🔎", "#d98841"),
        new("ProbeHeist", "Prospecting Probes", "🛰️", "#3fa796"),
        new("TowerDefence", "Launch Tower Loot", "🗼", "#e0b040"),
        new("HiddenBunker", "Hidden Bunker", "🚪", "#8d7b68"),
        new("LockedGate", "Locked Gate", "🔐", "#a08c5b"),
        new("CacheThemAll", "Uncovered Caches", "🎁", "#c98fd9"),
        new("HarvestSeason", "Lush Blooms", "🌺", "#6fbf5e"),
        new("BirdCity", "Bird City", "🐦", "#5fa8d3"),
        new("BuriedTreasure", "Beachcombing", "🏖️", "#e6c36a"),
        new("HuskusPocus", "Husk Graveyard", "🎃", "#e07b39"),
        new("Ceasefire", "Ceasefire", "🕊️", "#9fb8a5"),
        new("Redirection", "Redirection", "🔀", "#8c8fb0"),
    ];

    /// <summary>A condition by its name in the content files; one that is not known gets its words.</summary>
    /// <param name="key">The name.</param>
    /// <returns>The condition.</returns>
    public static MapCondition Of(string key) => All.FirstOrDefault(condition => condition.Key == key) ?? new MapCondition(key, Words.Of(key), "❔", "#777777");
}
