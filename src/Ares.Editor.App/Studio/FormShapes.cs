using System.Text.Json;
using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Fields;
using Ares.Editor.Core.Names;

namespace Ares.Editor.App.Studio;

/// <summary>How a value of a content file is laid out in a form.</summary>
public enum FormShape
{
    /// <summary>One value: a number, a switch, a text.</summary>
    Single,

    /// <summary>A <c>{min, max}</c> pair.</summary>
    Range,

    /// <summary>Nothing set.</summary>
    Nothing,

    /// <summary>A list of numbers.</summary>
    Numbers,

    /// <summary>A list of texts.</summary>
    Texts,

    /// <summary>A list of lists of numbers.</summary>
    Rows,

    /// <summary>A list of objects.</summary>
    Entries,

    /// <summary>A group of values.</summary>
    Group,
}

/// <summary>What the names in a group whose entries can be added and removed stand for.</summary>
public enum EntryKeys
{
    /// <summary>The group's members are fixed.</summary>
    Fixed,

    /// <summary>Technical names of items.</summary>
    Items,

    /// <summary>Tags of loot containers and loose items.</summary>
    LootTags,

    /// <summary>World names of maps.</summary>
    Maps,

    /// <summary>Any text.</summary>
    Text,
}

/// <summary>Works out the layout of the values of the content files.</summary>
public static class FormShapes
{
    /// <summary>How to lay out a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The shape.</returns>
    public static FormShape Of(JsonNode? value) => value switch
    {
        null => FormShape.Nothing,
        JsonObject pair when IsRange(pair) => FormShape.Range,
        JsonObject => FormShape.Group,
        JsonArray { Count: > 0 } list when list.All(entry => entry is JsonObject) => FormShape.Entries,
        JsonArray { Count: > 0 } list when list.All(entry => entry is JsonArray) => FormShape.Rows,
        JsonArray { Count: > 0 } list when list.All(entry => entry?.GetValueKind() == JsonValueKind.Number) => FormShape.Numbers,
        JsonArray => FormShape.Texts,
        _ => FormShape.Single,
    };

    // Whether an object only holds the two ends of a range.
    private static bool IsRange(JsonObject node) => node.Count == 2 && JsonEdit.Number(node, "min") is not null && JsonEdit.Number(node, "max") is not null;

    /// <summary>What the members of a group stand for, when they can be added and removed.</summary>
    /// <param name="file">The content file.</param>
    /// <param name="path">The member names that lead to the group.</param>
    /// <returns>The keys.</returns>
    public static EntryKeys KeysOf(string file, IReadOnlyList<string> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return (file, string.Join('/', path)) switch
        {
            ("bullet-impacts.json", "firearms") => EntryKeys.Items,
            ("item-quality-levels.json", "") => EntryKeys.Items,
            ("loot-spawn.json", "chances" or "looseChances") => EntryKeys.LootTags,
            ("loot-spawn.json", { } deep) when deep.StartsWith("conditionChances/", StringComparison.Ordinal) => EntryKeys.LootTags,
            ("arc-population.json", "budget/mapFactors") => EntryKeys.Maps,
            ("visibility-blockers.json", "radii") => EntryKeys.Text,
            _ => EntryKeys.Fixed,
        };
    }

    /// <summary>A member's name in words, with its icon: a known item or ARC by its own name, else as the field is described.</summary>
    /// <param name="names">The names.</param>
    /// <param name="member">The member.</param>
    /// <param name="fallback">What to say otherwise.</param>
    /// <returns>The label.</returns>
    public static string Label(ContentNames names, string member, string fallback)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(member);
        if (names.Book.Find(member) is { } thing)
        {
            return $"{Looks.Icon(thing)} {thing.Name}";
        }

        if (names.Book.Maps.FirstOrDefault(map => map.World == member || map.Scenario == member) is { } place)
        {
            return $"{place.Icon} {place.Name}";
        }

        if (member.Contains('.', StringComparison.Ordinal) && member.Contains("Loot", StringComparison.Ordinal))
        {
            return $"{Looks.TagIcon(member)} {fallback}";
        }

        return ArcCatalog.OfEnemyType(member) is { } arc ? arc.Name : fallback;
    }

    /// <summary>A name for an entry of a list: its own, or what it is about.</summary>
    /// <param name="names">The names.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="index">Its position.</param>
    /// <returns>The name.</returns>
    public static string TitleOf(ContentNames names, JsonObject entry, int index)
    {
        ArgumentNullException.ThrowIfNull(names);
        foreach (string member in (string[])["name", "title", "label"])
        {
            if (JsonEdit.Text(entry, member) is { Length: > 0 } text)
            {
                return text;
            }
        }

        if (JsonEdit.Text(entry, "item") is { } item)
        {
            return names.Of(item).Name;
        }

        return JsonEdit.Id(entry, "gameAssetId") is var id and not 0 ? names.Of(id).Name : $"#{index + 1}";
    }

    /// <summary>A value for a member that has none: what others like it have, else a zero when its name says it is a number.</summary>
    /// <param name="member">The member's name.</param>
    /// <param name="others">Objects like the one the member is in.</param>
    /// <returns>The value, or null when nothing tells what it could be.</returns>
    public static JsonNode? Starter(string member, IEnumerable<JsonObject> others)
    {
        ArgumentNullException.ThrowIfNull(others);
        if (others.Select(other => other[member]).FirstOrDefault(value => value is not null) is { } known)
        {
            return known.DeepClone();
        }

        FieldSpec spec = FieldDescriber.Describe(string.Empty, [member], JsonEdit.New(0));
        return spec.Unit is null ? null : JsonEdit.New(0);
    }
}
