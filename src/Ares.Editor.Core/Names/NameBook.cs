using System.Globalization;
using System.Text.Json;

namespace Ares.Editor.Core.Names;

/// <summary>
/// Turns the ids and technical names of the content files into names, from the game data. It reads what is there: with a
/// file missing, the things in it only show their technical name or id.
/// </summary>
public sealed class NameBook
{
    private readonly Dictionary<long, GameThing> _byId = [];
    private readonly Dictionary<string, GameThing> _byName = new(StringComparer.Ordinal);

    private NameBook()
    {
    }

    /// <summary>The items a player can own, by name.</summary>
    public IReadOnlyList<GameThing> Items { get; private set; } = [];

    /// <summary>The cosmetics, by name.</summary>
    public IReadOnlyList<GameThing> Cosmetics { get; private set; } = [];

    /// <summary>The skills, by name.</summary>
    public IReadOnlyList<GameThing> Skills { get; private set; } = [];

    /// <summary>The things quest goals can ask for, by name.</summary>
    public IReadOnlyList<GameThing> Targets { get; private set; } = [];

    /// <summary>The maps: scenario name (<c>TheDam</c>), world name (<c>TheDam_02_P</c>) and asset id.</summary>
    public IReadOnlyList<GameMap> Maps { get; private set; } = [];

    /// <summary>The ARCs each enemy table can spawn, by table name.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<EnemyGroup>> EnemyTables { get; private set; } = new Dictionary<string, IReadOnlyList<EnemyGroup>>();

    /// <summary>Reads the names of a game data folder.</summary>
    /// <param name="directory">The folder.</param>
    /// <returns>The names.</returns>
    public static NameBook Load(string directory)
    {
        NameBook book = new();
        Dictionary<long, string> names = [];
        foreach (JsonElement row in Rows(directory, "item-display-names.json"))
        {
            names.TryAdd(Id(row), Text(row, "name") ?? string.Empty);
        }

        Dictionary<long, double> values = [];
        foreach (JsonElement row in Rows(directory, "item-values.json"))
        {
            names.TryAdd(Id(row), Text(row, "name") ?? string.Empty);
            values.TryAdd(Id(row), Number(row, "economyValue"));
        }

        Dictionary<long, string[]> tags = [];
        foreach (JsonElement row in Rows(directory, "item-display-tags.json"))
        {
            tags.TryAdd(Id(row), Strings(row, "tags"));
        }

        book.ReadItems(directory, names, values, tags);
        book.ReadOthers(directory);
        return book;
    }

    /// <summary>What an asset id stands for, or null when the game data does not have it.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The thing, or null.</returns>
    public GameThing? Find(long id) => _byId.GetValueOrDefault(id);

    /// <summary>What a technical name stands for, or null when the game data does not have it.</summary>
    /// <param name="technicalName">The name.</param>
    /// <returns>The thing, or null.</returns>
    public GameThing? Find(string technicalName) => _byName.GetValueOrDefault(technicalName);

    private void ReadItems(string directory, Dictionary<long, string> names, Dictionary<long, double> values, Dictionary<long, string[]> tags)
    {
        // Variants of an item share its name: say what sets each apart.
        List<GameThing> items = [.. Rows(directory, "usable-items.json").Select(ItemOf).GroupBy(item => item.Name, StringComparer.Ordinal).SelectMany(Distinguish)];
        foreach (GameThing item in items)
        {
            Add(item);
        }

        foreach (JsonElement row in Rows(directory, "usable-items.json"))
        {
            if (Find(Id(row)) is not { } item || !row.TryGetProperty("qualityAssetIds", out JsonElement levels) || levels.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            int level = 0;
            foreach (JsonElement entry in levels.EnumerateArray())
            {
                level++;
                if (entry.TryGetInt64(out long id))
                {
                    Add(item with { Id = id, Name = $"{item.Name} {Words.Roman(level)}" }, byNameToo: false);
                }
            }
        }

        foreach ((long id, string name) in names)
        {
            Add(new GameThing(id, null, name, ThingKind.Item) { Tags = tags.GetValueOrDefault(id) ?? [] });
        }

        Items = [.. items.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)];
        return;

        GameThing ItemOf(JsonElement row)
        {
            long id = Id(row);
            string technical = Text(row, "technicalName") ?? string.Empty;
            return new GameThing(id, technical, names.GetValueOrDefault(id) is { Length: > 0 } name ? name : Words.Of(technical), ThingKind.Item)
            {
                Rarity = (int)Number(row, "rarity"),
                Category = (int)Number(row, "category"),
                MaxStack = (int)Number(row, "maxStack"),
                Value = values.TryGetValue(id, out double value) ? value : null,
                Tags = tags.GetValueOrDefault(id) ?? [],
            };
        }
    }

    private static GameThing SkillOf(JsonElement row)
    {
        string technical = Text(row, "name") ?? string.Empty;
        return new GameThing(Id(row), technical, Text(row, "displayName") is { Length: > 0 } name ? name : Words.Of(technical), ThingKind.Skill)
        {
            MaxStack = (int)Number(row, "maxLevel"),
        };
    }

    private static GameThing TargetOf(JsonElement row)
    {
        string technical = Text(row, "name") ?? string.Empty;
        return new GameThing(Id(row), technical, Words.Of(technical), ThingKind.Target);
    }

    private void ReadOthers(string directory)
    {
        List<GameThing> skills = [.. Rows(directory, "character-skills.json").Select(SkillOf)];
        List<GameThing> cosmetics = [];
        foreach (JsonElement row in Rows(directory, "cosmetics.json"))
        {
            string technical = Text(row, "technicalName") ?? string.Empty;
            string? slot = Strings(row, "tags").FirstOrDefault(tag => tag.StartsWith("Character.Slot.", StringComparison.Ordinal))?["Character.Slot.".Length..];
            string name = Text(row, "displayName") is { Length: > 0 } shown ? shown : Words.Of(technical);

            cosmetics.Add(new GameThing(Id(row), technical, Number(row, "kind") == 0 ? PartName(name, Words.Of(technical), Words.Of(slot ?? string.Empty)) : name, ThingKind.Cosmetic) { Slot = slot });
        }

        List<GameThing> targets = [.. Rows(directory, "quest-targets.json").Select(TargetOf)];
        List<GameMap> maps = [];
        foreach (JsonElement row in Rows(directory, "raid-maps.json"))
        {
            GameMap map = new(Text(row, "scenario") ?? string.Empty, Text(row, "world") ?? string.Empty, row.TryGetProperty("locationAssetId", out JsonElement id) ? id.GetInt64() : 0);
            maps.Add(map);
            Add(new GameThing(map.Id, map.Scenario, map.Name, ThingKind.Map));
        }

        Dictionary<string, IReadOnlyList<EnemyGroup>> tables = new(StringComparer.Ordinal);
        foreach (JsonElement row in Rows(directory, "enemy-tables.json"))
        {
            tables[Text(row, "name") ?? string.Empty] = [.. row.GetProperty("groups").EnumerateArray().Select(group => new EnemyGroup(Number(group, "weight"),
                [.. group.GetProperty("kinds").EnumerateArray().Select(kind => new EnemyKind(Text(kind, "enemyType") ?? string.Empty, (int)Number(kind, "min"), (int)Number(kind, "max")))]))];
        }

        foreach (JsonElement row in Rows(directory, "loadout-frames.json"))
        {
            string technical = Text(row, "technicalName") ?? string.Empty;
            Add(new GameThing(Id(row), technical, Words.Of(technical), ThingKind.Slot));
        }

        foreach (GameThing thing in skills.Concat(cosmetics).Concat(targets))
        {
            Add(thing);
        }

        Skills = [.. skills.OrderBy(skill => skill.Name, StringComparer.OrdinalIgnoreCase)];
        Cosmetics = [.. cosmetics.OrderBy(cosmetic => cosmetic.Name, StringComparer.OrdinalIgnoreCase)];
        Targets = [.. targets.OrderBy(target => target.Name, StringComparer.OrdinalIgnoreCase)];
        Maps = maps;
        EnemyTables = tables;
    }

    private void Add(GameThing thing, bool byNameToo = true)
    {
        if (thing.Id != 0)
        {
            _byId.TryAdd(thing.Id, thing);
        }

        if (byNameToo && thing.TechnicalName is { Length: > 0 } name)
        {
            _byName.TryAdd(name, thing);
        }
    }

    // Colours and parts of cosmetics are only called "Green" or "Off": say what of, without the slot every one of them names.
    private static string PartName(string name, string own, string slot)
    {
        if (own.Length <= name.Length)
        {
            return name;
        }

        string of = slot.Length > 0 && own.StartsWith(slot + " ", StringComparison.OrdinalIgnoreCase) ? own[(slot.Length + 1)..] : own;
        if (!of.EndsWith(name, StringComparison.OrdinalIgnoreCase))
        {
            return $"{name} ({of})";
        }

        of = of[..^name.Length].Trim();
        of = of.EndsWith(" Color", StringComparison.OrdinalIgnoreCase) ? of[..^" Color".Length] : of;
        return of.Length == 0 || of.Equals("Color", StringComparison.OrdinalIgnoreCase) ? name : $"{of} · {name}";
    }

    private static IEnumerable<GameThing> Distinguish(IGrouping<string, GameThing> same)
    {
        GameThing[] all = [.. same];
        if (all.Length == 1)
        {
            return all;
        }

        string[][] parts = [.. all.Select(item => (item.TechnicalName ?? string.Empty).Split('_'))];
        int common = 0;
        while (parts.All(part => part.Length > common) && parts.All(part => part[common] == parts[0][common]))
        {
            common++;
        }

        return all.Select((item, index) =>
        {
            string rest = string.Join('_', parts[index].Skip(common));
            string shown = int.TryParse(rest, NumberStyles.None, CultureInfo.InvariantCulture, out int level) ? $"level {level}"
                : rest.Length > 0 && char.IsAsciiDigit(rest[^1]) && item.Category == 16 ? $"level {rest[^1]}" : Words.Of(rest);
            return shown.Length == 0 ? item : item with { Name = $"{item.Name} · {shown}" };
        });
    }

    private static JsonElement[] Rows(string directory, string file)
    {
        string path = Path.Combine(directory, file);
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            using JsonDocument document = JsonDocument.Parse(stream);
            return document.RootElement.ValueKind == JsonValueKind.Array ? [.. document.RootElement.Clone().EnumerateArray()] : [];
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static long Id(JsonElement row) => row.TryGetProperty("assetId", out JsonElement id) && id.TryGetInt64(out long value) ? value : 0;

    private static string? Text(JsonElement row, string name) => row.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double Number(JsonElement row, string name) => row.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    private static string[] Strings(JsonElement row, string name) =>
        row.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Array ? [.. value.EnumerateArray().Select(entry => entry.GetString() ?? string.Empty)] : [];
}

/// <summary>A map of the game.</summary>
/// <param name="Scenario">Its name in <c>map-conditions.json</c> (<c>TheDam</c>).</param>
/// <param name="World">Its world name, which names its folder in <c>maps/</c> (<c>TheDam_02_P</c>).</param>
/// <param name="Id">Its asset id, as quests name it.</param>
public sealed record GameMap(string Scenario, string World, long Id)
{
    /// <summary>The name players know it by.</summary>
    public string Name => Traits.Name;

    /// <summary>An emoji that stands for it.</summary>
    public string Icon => Traits.Icon;

    /// <summary>Whether raids on it take place inside, under one big roof.</summary>
    public bool IsIndoors => Scenario == "MountainCompound";

    private (string Name, string Icon) Traits => Scenario switch
    {
        "TheDam" => ("Dam Battlegrounds", "🌊"),
        "BuriedCity" => ("Buried City", "🏙️"),
        "Spaceport" => ("Spaceport", "🚀"),
        "TheBlueGate" or "BlueGate" => ("Blue Gate", "⛰️"),
        "RivenTides" => ("Riven Tides", "🏖️"),
        "FrozenTrail" => ("Pendola Pass", "❄️"),
        "MountainCompound" => ("Stella Montis", "🔭"),
        _ => (Words.Of(Scenario), "🗺️"),
    };
}

/// <summary>One of the groups an enemy table can draw.</summary>
/// <param name="Weight">How likely it is, against the others.</param>
/// <param name="Kinds">The ARCs in it.</param>
public sealed record EnemyGroup(double Weight, IReadOnlyList<EnemyKind> Kinds);

/// <summary>A kind of ARC in an <see cref="EnemyGroup"/>.</summary>
/// <param name="EnemyType">Its enemy type (<c>DA_EnemyType_…</c>).</param>
/// <param name="Min">The fewest.</param>
/// <param name="Max">The most.</param>
public sealed record EnemyKind(string EnemyType, int Min, int Max);
