using System.Globalization;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// The first room of the Outpost with what stands in it (<c>moveIn</c> of <c>outpost.json</c>), and its levels. A piece stands in a
/// slot when the slot's place in the room names the piece's <c>aliasInstanceId</c>.
/// </summary>
public static class OutpostEdit
{
    /// <summary>The file with the rooms, slots and furniture.</summary>
    public const string FileName = "outpost.json";

    /// <summary>The file with what the Outpost sells.</summary>
    public const string OffersFileName = "outpost-offers.json";

    /// <summary>The <c>itemType</c> of a room.</summary>
    public const string Room = "OutpostRoom";

    /// <summary>The <c>itemType</c> of a piece of furniture.</summary>
    public const string Furniture = "OutpostFurniture";

    private const string AssetId = "gameAssetId";
    private const string Alias = "aliasInstanceId";
    private const string Slots = "slots";
    private const string Levels = "levels";
    private const string Rooms = "rooms";

    /// <summary>What a player gets when they move in: the first room, what stands in it, and what comes with it.</summary>
    /// <param name="outpost">The file.</param>
    /// <returns>The list, or null when the file has none.</returns>
    public static JsonArray? MovingIn(JsonNode outpost) => JsonEdit.List(JsonEdit.Group(JsonEdit.Group(outpost, "moveIn"), "rewardPackage"), "rewardedItems");

    /// <summary>The first room.</summary>
    /// <param name="outpost">The file.</param>
    /// <returns>The room, or null when the file has none.</returns>
    public static JsonObject? FirstRoom(JsonNode outpost)
    {
        HashSet<long> rooms = [.. Definitions(outpost, Room).Select(room => JsonEdit.Id(room, AssetId))];
        return MovingIn(outpost)?.OfType<JsonObject>().FirstOrDefault(given => rooms.Contains(JsonEdit.Id(given, AssetId)));
    }

    /// <summary>What stands in the first room, by the place of its slot.</summary>
    /// <param name="outpost">The file.</param>
    /// <returns>The slots that hold something.</returns>
    public static IReadOnlyList<(int Slot, JsonObject Piece)> Standing(JsonNode outpost)
    {
        Dictionary<string, JsonObject> named = (MovingIn(outpost) ?? []).OfType<JsonObject>().Where(given => JsonEdit.Text(given, Alias) is { Length: > 0 }).DistinctBy(given => JsonEdit.Text(given, Alias)).ToDictionary(given => JsonEdit.Text(given, Alias)!, StringComparer.Ordinal);
        return [.. (JsonEdit.List(FirstRoom(outpost), Slots) ?? []).Select((name, slot) => (slot, named.GetValueOrDefault(name?.ToString() ?? string.Empty))).Where(place => place.Item2 is not null).Select(place => (place.slot, place.Item2!))];
    }

    /// <summary>What can stand in a slot of the first room.</summary>
    /// <param name="outpost">The file.</param>
    /// <param name="slot">The slot's place.</param>
    /// <returns>The ids of the furniture.</returns>
    public static IReadOnlyList<long> Fitting(JsonNode outpost, int slot) => Fits(outpost).ElementAtOrDefault(slot) ?? [];

    /// <summary>What can stand in any slot of the first room that is empty.</summary>
    /// <param name="outpost">The file.</param>
    /// <returns>The ids of the furniture.</returns>
    public static IReadOnlyList<long> FittingAnywhere(JsonNode outpost)
    {
        long[][] fits = Fits(outpost);
        return [.. Empty(outpost).SelectMany(slot => fits.ElementAtOrDefault(slot) ?? []).Distinct()];
    }

    /// <summary>Puts another piece in the place of one.</summary>
    /// <param name="outpost">The file.</param>
    /// <param name="piece">The piece that stands there.</param>
    /// <param name="furniture">The other one's id.</param>
    public static void Swap(JsonNode outpost, JsonObject piece, long furniture)
    {
        ArgumentNullException.ThrowIfNull(piece);
        JsonEdit.Set(piece, AssetId, furniture);
        piece[Slots] = EmptySlots(outpost, furniture);
    }

    /// <summary>Puts a piece in the first empty slot of the first room that takes it.</summary>
    /// <param name="outpost">The file.</param>
    /// <param name="furniture">The piece's id.</param>
    /// <returns>Whether there was one.</returns>
    public static bool Place(JsonNode outpost, long furniture)
    {
        long[][] fits = Fits(outpost);
        int slot = Empty(outpost).FirstOrDefault(slot => fits.ElementAtOrDefault(slot)?.Contains(furniture) == true, -1);
        if (slot < 0 || MovingIn(outpost) is not { } given)
        {
            return false;
        }

        HashSet<string?> taken = [.. given.Select(entry => JsonEdit.Text(entry, Alias))];
        int number = 1;
        while (taken.Contains(number.ToString(CultureInfo.InvariantCulture)))
        {
            number++;
        }

        string alias = number.ToString(CultureInfo.InvariantCulture);
        JsonObject piece = OfferEdit.NewReward();
        JsonEdit.Set(piece, AssetId, furniture);
        JsonEdit.Set(piece, Alias, alias);
        piece[Slots] = EmptySlots(outpost, furniture);
        JsonEdit.List(FirstRoom(outpost), Slots)![slot] = alias;
        given.Add(piece);
        return true;
    }

    /// <summary>Takes a piece out of the first room, with what stands on it.</summary>
    /// <param name="outpost">The file.</param>
    /// <param name="piece">The piece.</param>
    public static void TakeOut(JsonNode outpost, JsonObject piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        if (MovingIn(outpost) is not { } given)
        {
            return;
        }

        string[] held = [.. (JsonEdit.List(piece, Slots) ?? []).Select(name => name?.ToString() ?? string.Empty).Where(name => name.Length > 0)];
        foreach (JsonObject inside in given.OfType<JsonObject>().Where(entry => held.Contains(JsonEdit.Text(entry, Alias), StringComparer.Ordinal)).ToArray())
        {
            TakeOut(outpost, inside);
        }

        string? alias = JsonEdit.Text(piece, Alias);
        foreach (JsonArray slots in given.Select(entry => JsonEdit.List(entry, Slots)).OfType<JsonArray>())
        {
            for (int slot = 0; slot < slots.Count; slot++)
            {
                if (slots[slot]?.ToString() == alias)
                {
                    slots[slot] = string.Empty;
                }
            }
        }

        given.Remove(piece);
    }

    /// <summary>Adds a level that one more room than the last one reaches, with nothing in it yet.</summary>
    /// <param name="outpost">The file.</param>
    public static void AddLevel(JsonNode outpost)
    {
        if (JsonEdit.List(outpost, Levels) is { } levels)
        {
            levels.Add(new JsonObject { [Rooms] = JsonEdit.New((levels.Count > 0 ? JsonEdit.Number(levels[^1], Rooms) ?? 0 : 0) + 1), ["rewards"] = new JsonArray() });
        }
    }

    private static IEnumerable<JsonObject> Definitions(JsonNode outpost, string type) => JsonEdit.Objects(outpost, "definitions").Where(definition => JsonEdit.Text(definition, "itemType") == type);

    private static JsonArray? SlotsOf(JsonNode outpost, long piece) =>
        JsonEdit.List(JsonEdit.Group(JsonEdit.Objects(outpost, "definitions").FirstOrDefault(definition => JsonEdit.Id(definition, AssetId) == piece), "slotConfig"), "slotAssetIDs");

    private static JsonArray EmptySlots(JsonNode outpost, long piece) => new([.. (SlotsOf(outpost, piece) ?? []).Select(_ => (JsonNode)string.Empty)]);

    // What each slot of the first room takes. Another room stands in a place of its own, which players buy.
    private static long[][] Fits(JsonNode outpost)
    {
        HashSet<long> furniture = [.. Definitions(outpost, Furniture).Select(piece => JsonEdit.Id(piece, AssetId))];
        ILookup<long, JsonObject> definitions = JsonEdit.Objects(outpost, "definitions").ToLookup(definition => JsonEdit.Id(definition, AssetId));
        return [.. (SlotsOf(outpost, JsonEdit.Id(FirstRoom(outpost), AssetId)) ?? []).Select(slot => definitions[(long)(JsonEdit.Number(slot) ?? 0)].SelectMany(definition => JsonEdit.List(JsonEdit.Group(definition, "slotConfig"), "allowedSlotAssetIds") ?? []).Select(id => (long)(JsonEdit.Number(id) ?? 0)).Where(furniture.Contains).ToArray())];
    }

    private static IEnumerable<int> Empty(JsonNode outpost) => (JsonEdit.List(FirstRoom(outpost), Slots) ?? []).Select((name, slot) => (Name: name?.ToString(), Slot: slot)).Where(place => string.IsNullOrEmpty(place.Name)).Select(place => place.Slot);
}
