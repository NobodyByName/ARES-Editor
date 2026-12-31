namespace Ares.Editor.Core.Names;

/// <summary>What an id or technical name of the content files stands for.</summary>
public enum ThingKind
{
    /// <summary>Nothing the game data or the content knows.</summary>
    Unknown,

    /// <summary>An item a player can own.</summary>
    Item,

    /// <summary>A cosmetic.</summary>
    Cosmetic,

    /// <summary>A skill of the skill tree or of an augment.</summary>
    Skill,

    /// <summary>A map.</summary>
    Map,

    /// <summary>A quest.</summary>
    Quest,

    /// <summary>A goal of a quest, or a group of goals.</summary>
    Goal,

    /// <summary>An invisible item that opens an offer: a learned recipe or a trader tier.</summary>
    Unlock,

    /// <summary>Somebody who sells things or gives quests.</summary>
    Trader,

    /// <summary>A part of the inventory: a slot, a container.</summary>
    Slot,

    /// <summary>Something a quest goal asks for: an object, a place, an enemy.</summary>
    Target,

    /// <summary>A project.</summary>
    Project,

    /// <summary>A piece of furniture for the Outpost.</summary>
    Furniture,

    /// <summary>A room of the Outpost.</summary>
    Room,

    /// <summary>A product of the store.</summary>
    Product,

    /// <summary>A kind of ARC.</summary>
    Arc,

    /// <summary>A map condition.</summary>
    Condition,

    /// <summary>ARCs, items or parts a goal names together, by a number.</summary>
    Group,

    /// <summary>A Trial.</summary>
    Trial,

    /// <summary>A Reward Pass itself, not an item that opens it.</summary>
    Pass,
}

/// <summary>Something the content files name by id or technical name.</summary>
/// <param name="Id">The asset id, or 0 when only the technical name is known.</param>
/// <param name="TechnicalName">The technical name, or null.</param>
/// <param name="Name">The name to show.</param>
/// <param name="Kind">What it is.</param>
public sealed record GameThing(long Id, string? TechnicalName, string Name, ThingKind Kind)
{
    private static readonly string[] s_rarityNames = [string.Empty, "Common", "Uncommon", "Rare", "Epic", "Legendary", "Amplified"];

    /// <summary>Rarity from 0 (none) to 6 (amplified), as ARES-Server's <c>ItemRarity</c>.</summary>
    public int Rarity { get; init; }

    /// <summary>Category, as ARES-Server's <c>ItemCategory</c>; -1 when it is not an item.</summary>
    public int Category { get; init; } = -1;

    /// <summary>The tags the game's menus sort it by.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>The largest stack.</summary>
    public int MaxStack { get; init; }

    /// <summary>What one is worth when sold, or null when the game data does not say.</summary>
    public double? Value { get; init; }

    /// <summary>The slot a cosmetic goes in (<c>Outfit</c>, <c>Hair</c>…), or null.</summary>
    public string? Slot { get; init; }

    /// <summary>Whether it is only a colour or part of another cosmetic, or a place for those.</summary>
    public bool IsPart { get; init; }

    /// <summary>The name of its rarity, or an empty text for none.</summary>
    public string RarityName => s_rarityNames[Math.Clamp(Rarity, 0, s_rarityNames.Length - 1)];
}

/// <summary>The colours and parts that belong to a cosmetic, by id.</summary>
/// <param name="First">Those it is worn with at first: one for each place it has for them.</param>
/// <param name="Others">Those that can take their place.</param>
public sealed record CosmeticParts(IReadOnlyList<long> First, IReadOnlyList<long> Others)
{
    /// <summary>The parts of something without any.</summary>
    public static CosmeticParts None { get; } = new([], []);
}
