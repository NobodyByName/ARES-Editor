using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>Changes to offers, upgrades and quests that touch more than one value.</summary>
public static class OfferEdit
{
    /// <summary>The <c>cost.discriminant</c> of an offer paid with items worth a total value.</summary>
    public const string ScrapValue = "itemScrapValue";

    private const string ItemAmounts = "itemAmounts";

    /// <summary>An id that no content file uses yet.</summary>
    /// <param name="library">The content files.</param>
    /// <returns>The id, positive.</returns>
    public static long NewId(ContentLibrary library) => NewIds(library)();

    /// <summary>Ids that no content file uses yet, each only once. Looking through every file takes a while, so take many from one call.</summary>
    /// <param name="library">The content files.</param>
    /// <returns>Gives another id, positive, each time it is called.</returns>
    public static Func<long> NewIds(ContentLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        HashSet<long> used = [];
        foreach (ContentFile file in library.Files)
        {
            Collect(file.Root, used);
        }

        return Next;

        long Next()
        {
            long id;
            do
            {
                id = Random.Shared.Next(100_000_000, int.MaxValue);
            }
            while (!used.Add(id));
            return id;
        }
    }

    /// <summary>
    /// Writes an offer's or upgrade's <c>costPackage</c> again from its <c>cost</c>: the server wants the same items in
    /// both, and none in the package when the cost is a scrap value.
    /// </summary>
    /// <param name="offer">The object with both.</param>
    public static void SyncCostPackage(JsonObject offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        if (JsonEdit.Group(offer, "cost") is not { } cost)
        {
            return;
        }

        JsonArray items = [];
        if (JsonEdit.Text(cost, "discriminant") == ItemAmounts)
        {
            foreach (JsonObject item in JsonEdit.Objects(cost, ItemAmounts))
            {
                items.Add(new JsonObject
                {
                    ["gameAssetId"] = JsonEdit.New(JsonEdit.Id(item, "gameAssetId")),
                    ["amount"] = JsonEdit.New(JsonEdit.Number(item, "amount") ?? 1),
                    ["durability"] = JsonEdit.New(1),
                });
            }
        }

        if (JsonEdit.Group(offer, "costPackage") is { } package)
        {
            if (!JsonNode.DeepEquals(package["costItems"], items))
            {
                package["costItems"] = items;
            }
        }
        else
        {
            offer["costPackage"] = new JsonObject { ["costItems"] = items };
        }
    }

    /// <summary>Changes how an offer is paid: with exact items, or with any of some items up to a value.</summary>
    /// <param name="offer">The offer.</param>
    /// <param name="byValue">Whether it is paid by value.</param>
    public static void SetPayment(JsonObject offer, bool byValue)
    {
        ArgumentNullException.ThrowIfNull(offer);
        offer["cost"] = byValue
            ? new JsonObject { ["discriminant"] = ScrapValue, ["itemIds"] = new JsonArray(), ["itemTags"] = new JsonArray(), ["value"] = JsonEdit.New(10_000) }
            : new JsonObject { ["discriminant"] = ItemAmounts, [ItemAmounts] = new JsonArray() };
        SyncCostPackage(offer);
    }

    /// <summary>A reward of a trader offer or a quest, before its item is set.</summary>
    /// <returns>The reward.</returns>
    public static JsonObject NewReward() => new()
    {
        ["gameAssetId"] = JsonEdit.New(0),
        ["amount"] = JsonEdit.New(1),
        ["durability"] = JsonEdit.New(1),
        ["slots"] = new JsonArray(),
        ["aliasInstanceId"] = string.Empty,
        ["maxAmount"] = JsonEdit.New(0),
        ["hideInUi"] = false,
    };

    /// <summary>Removes a goal from a quest, with the goals inside it and its place in its group.</summary>
    /// <param name="quest">The quest.</param>
    /// <param name="goalId">The goal's id; the quest's root goal stays.</param>
    /// <returns>Whether it was removed.</returns>
    public static bool RemoveGoal(JsonObject quest, long goalId)
    {
        ArgumentNullException.ThrowIfNull(quest);
        if (JsonEdit.Id(quest, "rootObjectiveGameAssetId") == goalId || JsonEdit.List(quest, "questObjectiveNodes") is not { } goals
            || goals.OfType<JsonObject>().FirstOrDefault(goal => JsonEdit.Id(goal, "gameAssetId") == goalId) is not { } removed)
        {
            return false;
        }

        foreach (long child in ChildrenOf(removed).ToArray())
        {
            RemoveGoal(quest, child);
        }

        foreach (JsonArray children in goals.Select(goal => JsonEdit.List(goal, "childGameAssetIds")).OfType<JsonArray>())
        {
            if (children.FirstOrDefault(child => (long?)JsonEdit.Number(child) == goalId) is { } link)
            {
                children.Remove(link);
            }
        }

        return goals.Remove(removed);
    }

    /// <summary>Removes the texts of goals a quest no longer has; the server refuses them.</summary>
    /// <param name="quest">The quest.</param>
    /// <param name="texts">The quest's goal texts by goal id.</param>
    /// <returns>Whether any were removed.</returns>
    public static bool RemoveUnusedTexts(JsonObject quest, JsonObject texts)
    {
        ArgumentNullException.ThrowIfNull(quest);
        ArgumentNullException.ThrowIfNull(texts);
        HashSet<string> goals = [.. JsonEdit.Objects(quest, "questObjectiveNodes").Select(goal => JsonEdit.Id(goal, "gameAssetId").ToString(CultureInfo.InvariantCulture))];
        string[] unused = [.. texts.Select(text => text.Key).Where(id => !goals.Contains(id))];
        foreach (string id in unused)
        {
            texts.Remove(id);
        }

        return unused.Length > 0;
    }

    /// <summary>Adds a copy of a goal after it in its group, under a new id.</summary>
    /// <param name="library">The content files, which the new id must not be in.</param>
    /// <param name="quest">The quest.</param>
    /// <param name="goalId">The goal to copy: one that is not a group, and is in one.</param>
    /// <returns>The copy's id, or null when the goal cannot be copied.</returns>
    public static long? CopyGoal(ContentLibrary library, JsonObject quest, long goalId)
    {
        ArgumentNullException.ThrowIfNull(quest);
        JsonArray? goals = JsonEdit.List(quest, "questObjectiveNodes");
        JsonObject? original = goals?.OfType<JsonObject>().FirstOrDefault(goal => JsonEdit.Id(goal, "gameAssetId") == goalId);
        JsonArray? group = goals?.Select(goal => JsonEdit.List(goal, "childGameAssetIds")).FirstOrDefault(children => children?.Any(child => (long?)JsonEdit.Number(child) == goalId) == true);
        if (goals is null || original is null || group is null || ChildrenOf(original).Any())
        {
            return null;
        }

        long id = NewId(library);
        JsonObject copy = (JsonObject)original.DeepClone();
        JsonEdit.Set(copy, "gameAssetId", id);
        goals.Insert(goals.IndexOf(original) + 1, copy);
        JsonNode link = group.First(child => (long?)JsonEdit.Number(child) == goalId)!;
        group.Insert(group.IndexOf(link) + 1, JsonEdit.New(id));
        return id;
    }

    /// <summary>The ids of the goals in a group of goals.</summary>
    /// <param name="goal">The group.</param>
    /// <returns>The ids, in order.</returns>
    public static IEnumerable<long> ChildrenOf(JsonObject goal) => (JsonEdit.List(goal, "childGameAssetIds") ?? []).Select(child => (long)(JsonEdit.Number(child) ?? 0));

    private static void Collect(JsonNode? node, HashSet<long> used)
    {
        switch (node)
        {
            case JsonObject members:
                foreach ((string name, JsonNode? value) in members)
                {
                    if (long.TryParse(name, out long key))
                    {
                        used.Add(key);
                    }

                    Collect(value, used);
                }

                break;
            case JsonArray entries:
                foreach (JsonNode? entry in entries)
                {
                    Collect(entry, used);
                }

                break;
            case JsonValue value when value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out long id):
                used.Add(id);
                break;
        }
    }
}
