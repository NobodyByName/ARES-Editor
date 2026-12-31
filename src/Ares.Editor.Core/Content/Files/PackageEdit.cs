using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// The items of a reward package (<c>rewardedItems</c>). An item can hold others, such as a weapon the skin it wears: its
/// <c>slots</c> name them by their <c>aliasInstanceId</c>.
/// </summary>
public static class PackageEdit
{
    private const string AssetId = "gameAssetId";
    private const string Alias = "aliasInstanceId";
    private const string Slots = "slots";

    /// <summary>The items another one of the package holds.</summary>
    /// <param name="items">The package's items.</param>
    /// <returns>The items with the one that holds them.</returns>
    public static ILookup<JsonObject, JsonObject> Held(JsonArray items)
    {
        ArgumentNullException.ThrowIfNull(items);
        JsonObject[] entries = [.. items.OfType<JsonObject>()];
        Dictionary<string, JsonObject> holders = new(StringComparer.Ordinal);
        foreach (JsonObject entry in entries)
        {
            foreach (string name in (JsonEdit.List(entry, Slots) ?? []).Select(name => name?.ToString() ?? string.Empty).Where(name => name.Length > 0))
            {
                holders.TryAdd(name, entry);
            }
        }

        return entries.Where(entry => HolderOf(entry) is not null).ToLookup(entry => HolderOf(entry)!);

        JsonObject? HolderOf(JsonObject entry) => holders.GetValueOrDefault(JsonEdit.Text(entry, Alias) ?? string.Empty);
    }

    /// <summary>Takes an item out, with what it holds and its place in what holds it.</summary>
    /// <param name="items">The package's items.</param>
    /// <param name="entry">The item.</param>
    public static void Remove(JsonArray items, JsonObject entry)
    {
        ArgumentNullException.ThrowIfNull(items);
        Clear(items, entry);
        if (JsonEdit.Text(entry, Alias) is { Length: > 0 } alias)
        {
            foreach (JsonArray slots in items.Select(other => JsonEdit.List(other, Slots)).OfType<JsonArray>())
            {
                for (int slot = 0; slot < slots.Count; slot++)
                {
                    if (slots[slot]?.ToString() == alias)
                    {
                        slots[slot] = string.Empty;
                    }
                }
            }
        }

        items.Remove(entry);
    }

    /// <summary>Puts another item in the place of one; what that held goes.</summary>
    /// <param name="items">The package's items.</param>
    /// <param name="entry">The item.</param>
    /// <param name="thing">The other item's id.</param>
    public static void Swap(JsonArray items, JsonObject entry, long thing)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Clear(items, entry);
        entry[Slots] = new JsonArray();
        JsonEdit.Set(entry, AssetId, thing);
    }

    private static void Clear(JsonArray items, JsonObject entry)
    {
        foreach (JsonObject held in Held(items)[entry].ToArray())
        {
            Remove(items, held);
        }
    }
}
