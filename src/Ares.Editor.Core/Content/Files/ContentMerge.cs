using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// Puts a changes file on top of the content file below it, exactly as ARES-Server does (its <c>ContentMerge</c>). Objects merge
/// member by member and lists with a key (<see cref="ContentLists"/>) entry by entry; every other value replaces the one below
/// it. <c>"$remove": true</c> takes out the entry or the member it stands in. An added entry goes last.
/// </summary>
/// <param name="lists">The lists of the file.</param>
/// <param name="invalid">Makes the error for a problem at a place of the changes file.</param>
internal sealed class ContentMerge(ContentLists lists, Func<string, string, EditorDataException> invalid)
{
    /// <summary>The member that takes out what it stands in.</summary>
    public const string Remove = "$remove";

    // Members that say which kind of thing an object is. An object of another kind replaces the one below.
    private static readonly string[] s_kinds = ["discriminant", "discriminator"];

    /// <summary>Merges a changes file.</summary>
    /// <param name="below">The content below it, which the merge may change.</param>
    /// <param name="changes">The changes file.</param>
    /// <returns>The merged content.</returns>
    /// <exception cref="EditorDataException">An entry has no key or stands there twice, or <c>$remove</c> has nothing to take out.</exception>
    public JsonNode? Apply(JsonNode? below, JsonNode? changes) => Merge(below, changes, "$", string.Empty);

    /// <summary>Whether a change of an object is merged into the one below, rather than replacing it.</summary>
    /// <param name="below">The object below.</param>
    /// <param name="change">The change, or the object it leads to.</param>
    /// <returns>True when both are of the same kind.</returns>
    public static bool SameKind(JsonObject below, JsonObject change) => s_kinds.All(kind => !change.ContainsKey(kind) || JsonNode.DeepEquals(change[kind], below[kind]));

    /// <summary>The price the game shows for a cost: the server fills it in when a change sets only the cost.</summary>
    /// <param name="cost">The cost.</param>
    /// <returns>The items of the price.</returns>
    public static JsonArray ShownPrice(JsonObject cost) => new([.. (cost["itemAmounts"] as JsonArray ?? []).OfType<JsonObject>().Select(Shown)]);

    /// <summary>How messages name the entry of a list with a key.</summary>
    /// <param name="place">The place of the list.</param>
    /// <param name="key">Its key.</param>
    /// <param name="id">The entry's value of the key.</param>
    /// <returns>The name.</returns>
    public static string Entry(string place, string key, JsonNode? id) => $"{place}[{key} {id}]";

    private JsonNode? Merge(JsonNode? below, JsonNode? change, string path, string place)
    {
        switch (below, change)
        {
            case (JsonObject members, JsonObject changed) when SameKind(members, changed):
                MergeMembers(members, changed, path, place);
                return below;
            case (JsonArray entries, JsonArray changed) when lists.Key(path) is { } key:
                MergeEntries(entries, changed, key, path, place);
                return below;
            default:
                return JsonNode.DeepEquals(below, change) ? below : change?.DeepClone();
        }
    }

    private void MergeMembers(JsonObject members, JsonObject changed, string path, string place)
    {
        foreach ((string name, JsonNode? change) in changed)
        {
            string member = place.Length == 0 ? name : $"{place}.{name}";
            bool there = members.TryGetPropertyValue(name, out JsonNode? below);
            if (Removes(change, member))
            {
                RequireThere(there, member);
                members.Remove(name);
            }
            else if (!there)
            {
                members[name] = change?.DeepClone();
            }
            else if (Merge(below, change, lists.Member(path, name), member) is var merged && !ReferenceEquals(merged, below))
            {
                members[name] = merged;
            }
        }

        if (changed.ContainsKey("cost") && !changed.ContainsKey("costPackage") && members["cost"] is JsonObject cost && members["costPackage"] is JsonObject shown)
        {
            shown["costItems"] = ShownPrice(cost);
        }
    }

    private void MergeEntries(JsonArray entries, JsonArray changed, string key, string path, string place)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        for (int index = 0; index < changed.Count; index++)
        {
            if (changed[index] is not JsonObject change || change[key] is not JsonValue id)
            {
                throw invalid($"{place}[{index}]", $"needs {key}, which says which entry it changes or adds");
            }

            string entry = Entry(place, key, id);
            if (!seen.Add(entry))
            {
                throw invalid(entry, "is there twice");
            }

            JsonNode? below = entries.FirstOrDefault(other => JsonNode.DeepEquals((other as JsonObject)?[key], id));
            if (Removes(change, entry))
            {
                RequireThere(below is not null, entry);
                entries.Remove(below);
            }
            else if (below is null)
            {
                entries.Add(change.DeepClone());
            }
            else if (Merge(below, change, $"{path}[]", entry) is var merged && !ReferenceEquals(merged, below))
            {
                entries[entries.IndexOf(below)] = merged;
            }
        }
    }

    private bool Removes(JsonNode? change, string place)
    {
        if (change is not JsonObject members || !members.TryGetPropertyValue(Remove, out JsonNode? remove))
        {
            return false;
        }

        return remove?.GetValueKind() == JsonValueKind.True ? true : throw invalid(place, $"{Remove} can only be true");
    }

    private void RequireThere(bool there, string place)
    {
        if (!there)
        {
            throw invalid(place, $"{Remove} has nothing to take out: the content below does not have it (any more)");
        }
    }

    // An item of a price as the game shows it: the price of an undamaged one.
    private static JsonNode Shown(JsonObject price)
    {
        JsonObject shown = price.DeepClone().AsObject();
        shown["durability"] = 1;
        return shown;
    }
}
