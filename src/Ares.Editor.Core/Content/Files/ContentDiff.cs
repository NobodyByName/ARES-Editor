using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// Works out the changes file that turns shipped content into edited content: the reverse of <see cref="ContentMerge"/>. It holds
/// only what differs. The order of a list with a key cannot be changed that way, so it is not compared.
/// </summary>
/// <param name="lists">The lists of the file.</param>
/// <param name="invalid">Makes the error for a problem at a place of the edited content.</param>
internal sealed class ContentDiff(ContentLists lists, Func<string, string, EditorDataException> invalid)
{
    private const string Cost = "cost";
    private const string CostPackage = "costPackage";

    /// <summary>The changes between two versions of a file.</summary>
    /// <param name="below">The shipped content.</param>
    /// <param name="now">The edited content.</param>
    /// <param name="written">The changes file so far, or null. What it sets to the value it still has stays, even when the shipped value is the same.</param>
    /// <returns>The changes, or null when there are none.</returns>
    /// <exception cref="EditorDataException">Two entries of a list with a key have the same one, or an entry has none.</exception>
    public JsonNode? Of(JsonNode below, JsonNode now, JsonNode? written) => Differs(below, now, written, "$", string.Empty, out JsonNode? change) ? change : null;

    private bool Differs(JsonNode? below, JsonNode? now, JsonNode? written, string path, string place, out JsonNode? change)
    {
        switch (below, now)
        {
            case (JsonObject before, JsonObject after) when ContentMerge.SameKind(before, after):
                JsonObject members = Members(before, after, written as JsonObject, path, place);
                change = members;
                return members.Count > 0;
            case (JsonArray before, JsonArray after) when lists.Key(path) is { } key:
                JsonArray entries = Entries(before, after, written as JsonArray, key, path, place);
                change = entries;
                return entries.Count > 0;
            default:
                change = now?.DeepClone();
                return !JsonNode.DeepEquals(below, now) || (written is not null && JsonNode.DeepEquals(written, now));
        }
    }

    private JsonObject Members(JsonObject before, JsonObject after, JsonObject? written, string path, string place)
    {
        JsonObject changes = [];
        foreach ((string name, JsonNode? value) in after)
        {
            if (!before.TryGetPropertyValue(name, out JsonNode? below))
            {
                changes[name] = value?.DeepClone();
            }
            else if (Differs(below, value, written?[name], lists.Member(path, name), place.Length == 0 ? name : $"{place}.{name}", out JsonNode? change))
            {
                changes[name] = change;
            }
        }

        foreach (string name in before.Select(member => member.Key).Where(name => !after.ContainsKey(name)))
        {
            changes[name] = new JsonObject { [ContentMerge.Remove] = true };
        }

        // The server fills in the shown price for a changed cost, so it is written only when it is something else.
        if (!changes.ContainsKey(Cost) || after[Cost] is not JsonObject cost || before[CostPackage] is not JsonObject shownBefore || after[CostPackage] is not JsonObject shown)
        {
            return changes;
        }

        JsonObject filled = shownBefore.DeepClone().AsObject();
        filled["costItems"] = ContentMerge.ShownPrice(cost);
        changes.Remove(CostPackage);
        if (!JsonNode.DeepEquals(filled, shown))
        {
            changes[CostPackage] = shown.DeepClone();
        }

        return changes;
    }

    private JsonArray Entries(JsonArray before, JsonArray after, JsonArray? written, string key, string path, string place)
    {
        JsonArray changes = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        for (int index = 0; index < after.Count; index++)
        {
            if (after[index] is not JsonObject entry || entry[key] is not JsonValue id)
            {
                throw invalid($"{place}[{index}]", $"needs a {key}: the server finds the entries of this list by it");
            }

            string name = ContentMerge.Entry(place, key, id);
            if (!seen.Add(name))
            {
                throw invalid(name, $"is there twice, but the server finds the entries of this list by their {key}. Give each its own");
            }

            if (Find(before, key, id) is not { } below)
            {
                changes.Add(entry.DeepClone());
            }
            else if (Differs(below, entry, Find(written, key, id), $"{path}[]", name, out JsonNode? change) && change is JsonObject members)
            {
                changes.Add(Named(key, id, members));
            }
        }

        foreach (JsonObject gone in before.OfType<JsonObject>().Where(entry => !seen.Contains(ContentMerge.Entry(place, key, entry[key]))))
        {
            changes.Add(new JsonObject { [key] = gone[key]?.DeepClone(), [ContentMerge.Remove] = true });
        }

        return changes;
    }

    private static JsonObject? Find(JsonArray? list, string key, JsonNode id) => list?.OfType<JsonObject>().FirstOrDefault(entry => JsonNode.DeepEquals(entry[key], id));

    // The key first: it says which entry the rest is about.
    private static JsonObject Named(string key, JsonNode id, JsonObject members)
    {
        JsonObject named = new() { [key] = id.DeepClone() };
        foreach ((string name, JsonNode? value) in members)
        {
            if (name != key)
            {
                named[name] = value?.DeepClone();
            }
        }

        return named;
    }
}
