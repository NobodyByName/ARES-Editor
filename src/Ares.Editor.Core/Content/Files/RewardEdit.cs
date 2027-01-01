using System.Text.Json.Nodes;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// What a Reward Pass or the store gives: a list of items, each with an <c>amount</c> when it is more than one and with what sits in it as
/// <c>parts</c>. An outfit has the colours and parts it is worn with in it, and those that can take their place follow it.
/// </summary>
public static class RewardEdit
{
    private const string Item = "item";
    private const string Amount = "amount";
    private const string Parts = "parts";

    /// <summary>What a list has to have so that it gives a thing.</summary>
    /// <param name="book">The names, which know the parts.</param>
    /// <param name="thing">The thing's id.</param>
    /// <returns>The thing with what sits in it, then its other colours and parts.</returns>
    public static IReadOnlyList<JsonObject> Of(NameBook book, long thing)
    {
        ArgumentNullException.ThrowIfNull(book);
        CosmeticParts parts = book.PartsOf(thing);
        JsonObject whole = One(thing);
        if (parts.First.Count > 0)
        {
            whole[Parts] = new JsonArray([.. parts.First.Select(One)]);
        }

        return [whole, .. parts.Others.Select(One)];
    }

    /// <summary>The entries of a list that are colours or parts of something else in it.</summary>
    /// <param name="book">The names, which know the parts.</param>
    /// <param name="list">The list.</param>
    /// <returns>The entries with the one they belong to.</returns>
    public static ILookup<JsonObject, JsonObject> PartsIn(NameBook book, JsonArray list)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(list);
        JsonObject[] entries = [.. list.OfType<JsonObject>()];
        Dictionary<long, JsonObject> owners = [];
        foreach (JsonObject entry in entries)
        {
            CosmeticParts parts = book.PartsOf(JsonEdit.Id(entry, Item));
            foreach (long part in parts.First.Concat(parts.Others))
            {
                owners.TryAdd(part, entry);
            }
        }

        return entries.Where(entry => owners.ContainsKey(JsonEdit.Id(entry, Item))).ToLookup(entry => owners[JsonEdit.Id(entry, Item)]);
    }

    /// <summary>Takes an entry out, with the colours and parts that came with it.</summary>
    /// <param name="book">The names, which know the parts.</param>
    /// <param name="list">The list.</param>
    /// <param name="entry">The entry.</param>
    public static void Remove(NameBook book, JsonArray list, JsonObject entry)
    {
        ArgumentNullException.ThrowIfNull(list);
        foreach (JsonObject part in PartsIn(book, list)[entry].ToArray())
        {
            list.Remove(part);
        }

        list.Remove(entry);
    }

    /// <summary>Puts another thing in the place of an entry, once.</summary>
    /// <param name="book">The names, which know the parts.</param>
    /// <param name="list">The list.</param>
    /// <param name="entry">The entry; its colours and parts go with it.</param>
    /// <param name="thing">The other thing's id.</param>
    public static void Swap(NameBook book, JsonArray list, JsonObject entry, long thing)
    {
        ArgumentNullException.ThrowIfNull(list);
        int index = list.IndexOf(entry);
        Remove(book, list, entry);
        foreach (JsonObject one in Of(book, thing))
        {
            list.Insert(Math.Min(index++, list.Count), one);
        }
    }

    /// <summary>Sets how many an entry gives. One is what the server takes when nothing is said.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="amount">How many.</param>
    public static void SetAmount(JsonObject entry, double amount)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (amount > 1)
        {
            JsonEdit.Set(entry, Amount, amount);
        }
        else
        {
            entry.Remove(Amount);
        }
    }

    private static JsonObject One(long thing) => new() { [Item] = JsonEdit.New(thing) };
}
