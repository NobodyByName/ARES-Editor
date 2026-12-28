using System.Text.Json;
using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Names;

namespace Ares.Editor.App.Studio;

/// <summary>Finds offers and recipes by what is in them, and makes new ones.</summary>
public static class OfferSearch
{
    /// <summary>Whether an entry has every word of a search in its texts or the names of its ids.</summary>
    /// <param name="names">The names.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="query">The search.</param>
    /// <returns>True if so.</returns>
    public static bool Matches(ContentNames names, JsonObject entry, string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        string[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return true;
        }

        List<string> texts = [];
        Collect(names, entry, texts);
        return words.All(word => texts.Any(text => text.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>A new trader offer that sells one thing, at the price and in the shape of another offer.</summary>
    /// <param name="like">The other offer.</param>
    /// <param name="id">The new one's id.</param>
    /// <param name="thing">What it sells.</param>
    /// <returns>The offer.</returns>
    public static JsonObject Selling(JsonObject like, long id, GameThing thing)
    {
        ArgumentNullException.ThrowIfNull(like);
        ArgumentNullException.ThrowIfNull(thing);
        JsonObject offer = (JsonObject)like.DeepClone();
        JsonEdit.Set(offer, "offerId", id);
        JsonEdit.Set(offer, "title", thing.Name);
        offer["requiredItems"] = new JsonArray();
        JsonObject reward = OfferEdit.NewReward();
        JsonEdit.Set(reward, "gameAssetId", thing.Id);
        offer["rewardPackage"] = new JsonObject { ["rewardedItems"] = new JsonArray(reward) };
        return offer;
    }

    /// <summary>A copy of the items the last entry of a list names, for a new entry to start with.</summary>
    /// <param name="list">The list.</param>
    /// <param name="name">The member that holds the items.</param>
    /// <returns>The items; none when the list has no entry with any.</returns>
    public static JsonArray ItemsLikeLast(JsonArray list, string name)
    {
        ArgumentNullException.ThrowIfNull(list);
        return list.OfType<JsonObject>().Select(entry => JsonEdit.List(entry, name)).LastOrDefault(items => items?.Count > 0)?.DeepClone() as JsonArray ?? [];
    }

    private static void Collect(ContentNames names, JsonNode? node, List<string> texts)
    {
        switch (node)
        {
            case JsonObject members:
                foreach (JsonNode? value in members.Select(member => member.Value))
                {
                    Collect(names, value, texts);
                }

                break;
            case JsonArray entries:
                foreach (JsonNode? entry in entries)
                {
                    Collect(names, entry, texts);
                }

                break;
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                string text = value.GetValue<string>();
                texts.Add(names.Book.Find(text)?.Name ?? text);
                break;
            case JsonValue value when value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out long id) && Math.Abs(id) > 100_000:
                texts.Add(names.Of(id).Name);
                break;
        }
    }
}
