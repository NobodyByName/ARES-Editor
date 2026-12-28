using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// One of the two stashes of <c>stash.json</c>: a chain of container sizes, each with an upgrade to the next. A new size uses
/// a container the game's own stash slot accepts and no other size uses; the game has a limited number of those.
/// </summary>
/// <param name="root">The file's root.</param>
/// <param name="slotMember">The member naming the stash's slot.</param>
/// <param name="firstMember">The member naming its first size.</param>
public sealed class StashEdit(JsonObject root, string slotMember, string firstMember)
{
    /// <summary>The member that holds a size's slot count.</summary>
    public const string SlotCount = "numberOfSlots";

    private const string AssetId = "gameAssetId";
    private const string SlotConfig = "slotConfig";
    private const string Upgrade = "upgrade";
    private const string Next = "nextItemGameAssetId";
    private const string Definitions = "definitions";
    private const string Level = "qualityLevel";
    private const long RoundPrice = 1000;

    /// <summary>The normal stash.</summary>
    /// <param name="root">The file's root.</param>
    /// <returns>The stash.</returns>
    public static StashEdit Main(JsonObject root) => new(root, "stashSlot", "firstContainer");

    /// <summary>The Bonus stash.</summary>
    /// <param name="root">The file's root.</param>
    /// <returns>The stash.</returns>
    public static StashEdit Bonus(JsonObject root) => new(root, "bonusStashSlot", "firstBonusContainer");

    /// <summary>The slots of a size.</summary>
    /// <param name="size">The size's definition.</param>
    /// <returns>The number of slots.</returns>
    public static double Slots(JsonObject size) => JsonEdit.Number(JsonEdit.Group(size, SlotConfig), SlotCount) ?? 0;

    /// <summary>The sizes from the first, each upgraded into the next.</summary>
    /// <returns>Their definitions.</returns>
    public IReadOnlyList<JsonObject> Sizes()
    {
        List<JsonObject> sizes = [];
        for (long id = JsonEdit.Id(root, firstMember); id != 0 && Definition(id) is { } size && !sizes.Contains(size); id = JsonEdit.Id(JsonEdit.Group(size, Upgrade), Next))
        {
            sizes.Add(size);
        }

        return sizes;
    }

    /// <summary>How many sizes can still be added.</summary>
    /// <returns>The number of containers nothing uses.</returns>
    public int Spare() => SpareIds().Count();

    /// <summary>
    /// Adds a size after the largest, as much larger as that one was than the one before it, at a price that rises as the last one did.
    /// </summary>
    /// <returns>False when no container is left, or the chain is too short to continue.</returns>
    public bool Add()
    {
        IReadOnlyList<JsonObject> sizes = Sizes();
        long id = SpareIds().FirstOrDefault();
        if (sizes.Count < 2 || id == 0 || JsonEdit.List(root, Definitions) is not { } definitions)
        {
            return false;
        }

        JsonObject last = sizes[^1];
        JsonObject before = sizes[^2];
        JsonObject? size = Definition(id);
        if (size is null)
        {
            size = (JsonObject)last.DeepClone();
            JsonEdit.Set(size, AssetId, id);
            JsonEdit.Set(size, Level, (JsonEdit.Number(last, Level) ?? 0) + 1);
            JsonEdit.Set(JsonEdit.Group(size, SlotConfig)!, SlotCount, Slots(last) + Math.Max(1, Slots(last) - Slots(before)));
            definitions.Add(size);
        }

        JsonObject upgrade = (JsonObject)before[Upgrade]!.DeepClone();
        JsonEdit.Set(upgrade, Next, id);
        RaisePrice(upgrade, sizes.Count > 2 ? JsonEdit.Group(sizes[^3], Upgrade) : null);
        last[Upgrade] = upgrade;
        return true;
    }

    /// <summary>Whether the largest size can go: only one the shipped file does not have, because accounts may own the others.</summary>
    /// <param name="shipped">The shipped file's root.</param>
    /// <returns>True if so.</returns>
    public bool CanRemoveLast(JsonObject shipped) => Sizes().Count > new StashEdit(shipped, slotMember, firstMember).Sizes().Count;

    /// <summary>Takes out the largest size.</summary>
    /// <param name="shipped">The shipped file's root, whose definitions stay.</param>
    public void RemoveLast(JsonObject shipped)
    {
        IReadOnlyList<JsonObject> sizes = Sizes();
        if (!CanRemoveLast(shipped) || sizes.Count < 2)
        {
            return;
        }

        sizes[^2].Remove(Upgrade);
        long id = JsonEdit.Id(sizes[^1], AssetId);
        if (JsonEdit.Objects(shipped, Definitions).FirstOrDefault(definition => JsonEdit.Id(definition, AssetId) == id) is not { } original)
        {
            JsonEdit.List(root, Definitions)!.Remove(sizes[^1]);
        }
        else
        {
            JsonArray definitions = JsonEdit.List(root, Definitions)!;
            definitions[definitions.IndexOf(sizes[^1])] = original.DeepClone();
        }
    }

    // The containers the stash's slot accepts that no size of either stash is. A stash's own unused sizes come first, smallest first.
    private IEnumerable<long> SpareIds()
    {
        HashSet<long> used = [.. Main(root).Sizes().Concat(Bonus(root).Sizes()).Select(size => JsonEdit.Id(size, AssetId))];
        long first = JsonEdit.Id(root, firstMember);
        return (JsonEdit.List(JsonEdit.Group(Definition(JsonEdit.Id(root, slotMember)), SlotConfig), "allowedSlotAssetIds") ?? [])
            .Select(entry => (long)(JsonEdit.Number(entry) ?? 0))
            .Where(id => id != 0 && !used.Contains(id))
            .Select(id => (Id: id, Definition: Definition(id)))
            .Where(entry => entry.Definition is null || JsonEdit.Id(entry.Definition, "baseGameAssetId") == first)
            .OrderBy(entry => entry.Definition is null ? double.MaxValue : JsonEdit.Number(entry.Definition, Level) ?? 0)
            .Select(entry => entry.Id);
    }

    private JsonObject? Definition(long id) => JsonEdit.Objects(root, Definitions).FirstOrDefault(definition => JsonEdit.Id(definition, AssetId) == id);

    private static void RaisePrice(JsonObject upgrade, JsonObject? earlier)
    {
        if (Price(upgrade) is not { } price)
        {
            return;
        }

        double now = JsonEdit.Number(price.Holder, price.Member) ?? 0;
        double then = Price(earlier) is { } other ? JsonEdit.Number(other.Holder, other.Member) ?? 0 : 0;
        double factor = then > 0 && now > then ? now / then : 1.5;
        JsonEdit.Set(price.Holder, price.Member, Math.Max(1, now >= RoundPrice ? Math.Round(now * factor / RoundPrice) * RoundPrice : Math.Round(now * factor)));
        OfferEdit.SyncCostPackage(upgrade);
    }

    // Where an upgrade's price is: the amount of its one item, or its scrap value.
    private static (JsonObject Holder, string Member)? Price(JsonObject? upgrade) => JsonEdit.Group(upgrade, "cost") switch
    {
        { } cost when cost.ContainsKey("value") => (cost, "value"),
        { } cost when JsonEdit.Objects(cost, "itemAmounts").FirstOrDefault() is { } item => (item, "amount"),
        _ => null,
    };
}
