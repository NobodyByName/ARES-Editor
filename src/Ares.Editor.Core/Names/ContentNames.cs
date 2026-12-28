using System.Globalization;
using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;

namespace Ares.Editor.Core.Names;

/// <summary>Somebody who sells things or gives quests.</summary>
/// <param name="Id">The asset id.</param>
/// <param name="Name">The name.</param>
/// <param name="Icon">An emoji for them.</param>
/// <param name="Trade">What they deal in.</param>
/// <param name="Color">Their colour.</param>
public sealed record Trader(long Id, string Name, string Icon, string Trade, string Color);

/// <summary>
/// Names everything the content files refer to by id: what the game data names, and what only the content does, such as
/// quests, goals and learned recipes.
/// </summary>
public sealed class ContentNames
{
    private readonly ContentLibrary _library;
    private Dictionary<long, GameThing>? _content;

    /// <summary>Creates the names of a server.</summary>
    /// <param name="book">The names of its game data.</param>
    /// <param name="library">Its content files.</param>
    public ContentNames(NameBook book, ContentLibrary library)
    {
        Book = book;
        _library = library;
    }

    /// <summary>The traders. The game data does not name them by id; who is who follows from what they sell.</summary>
    public static IReadOnlyList<Trader> Traders { get; } =
    [
        new(-284744277, "Shani", "📡", "Security & gadgets", "#6fb7ff"),
        new(-1431231910, "Celeste", "🌱", "Materials for seeds", "#8fd694"),
        new(-413627600, "Apollo", "💣", "Grenades & utility", "#ffb35c"),
        new(-509224542, "Tian Wen", "🔫", "Weapons & ammo", "#ff7f7f"),
        new(1308805230, "Lance", "🩺", "Augments, shields & meds", "#c79bff"),
        new(-1970796639, "Juanito", "🎪", "Nomadic Envoy", "#f2c94c"),
    ];

    /// <summary>The names of the game data.</summary>
    public NameBook Book { get; }

    /// <summary>Call after an edit: what the content names may have changed.</summary>
    public void Refresh() => _content = null;

    /// <summary>What an id stands for; something unknown gets its number as its name.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The thing.</returns>
    public GameThing Of(long id) => Book.Find(id) ?? (_content ??= Read()).GetValueOrDefault(id)
        ?? new GameThing(id, null, id == 0 ? "Nothing" : string.Create(CultureInfo.InvariantCulture, $"Unknown #{id}"), ThingKind.Unknown);

    /// <summary>What a technical name stands for; something unknown is named by its words.</summary>
    /// <param name="technicalName">The name.</param>
    /// <returns>The thing.</returns>
    public GameThing Of(string technicalName) => Book.Find(technicalName) ?? new GameThing(0, technicalName, Words.Of(technicalName), ThingKind.Unknown);

    private Dictionary<long, GameThing> Read()
    {
        Dictionary<long, GameThing> things = [];
        foreach (Trader trader in Traders)
        {
            Add(trader.Id, trader.Name, ThingKind.Trader);
        }

        if (_library.Find("quest-texts.json")?.Root["en"] is JsonObject texts)
        {
            foreach ((string id, JsonNode? text) in texts)
            {
                AddText(id, text, ThingKind.Quest);
                foreach ((string goal, JsonNode? line) in JsonEdit.Group(text, "goals") ?? [])
                {
                    AddText(goal, line, ThingKind.Goal);
                }
            }
        }

        if (_library.Find("workshop-offers.json")?.Root is JsonArray sellers)
        {
            foreach (JsonObject offer in sellers.SelectMany(seller => JsonEdit.Objects(seller, "offers")))
            {
                AddUnlocks(offer, JsonEdit.Objects(offer, "rewards"));
            }

            // An offer that only gives an unlock item teaches what the offers asking for it make.
            foreach (JsonObject seller in sellers.OfType<JsonObject>())
            {
                Add(JsonEdit.Id(seller, "owner"), JsonEdit.Text(seller, "name") ?? "Seller", ThingKind.Slot);
            }
        }

        foreach (JsonObject recipe in JsonEdit.Objects(_library.Find("field-crafting.json")?.Root, "recipes"))
        {
            AddUnlocks(recipe, JsonEdit.Objects(recipe, "rewards"));
        }

        if (_library.Find("trader-offers.json")?.Root is JsonArray offers)
        {
            foreach (JsonObject offer in offers.OfType<JsonObject>())
            {
                foreach (JsonObject required in JsonEdit.Objects(offer, "requiredItems"))
                {
                    long owner = JsonEdit.Id(offer, "ownerGameAssetId");
                    Add(JsonEdit.Id(required, "itemGameAssetId"), $"{Traders.FirstOrDefault(trader => trader.Id == owner)?.Name ?? "Trader"} tier unlock", ThingKind.Unlock);
                }
            }
        }

        ReadSlots(things);
        return things;

        void Add(long id, string name, ThingKind kind)
        {
            if (id != 0)
            {
                things.TryAdd(id, new GameThing(id, null, name, kind));
            }
        }

        void AddText(string id, JsonNode? text, ThingKind kind)
        {
            if (long.TryParse(id, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number))
            {
                Add(number, JsonEdit.Text(text, "title") ?? JsonEdit.Text(text, "description") ?? id, kind);
            }
        }

        void AddUnlocks(JsonObject offer, IEnumerable<JsonObject> rewards)
        {
            string made = rewards.FirstOrDefault() is { } reward ? Book.Find(JsonEdit.Id(reward, "gameAssetId"))?.Name ?? JsonEdit.Text(offer, "title") ?? "recipe" : "recipe";
            foreach (JsonObject required in JsonEdit.Objects(offer, "requiredItems"))
            {
                Add(JsonEdit.Id(required, "gameAssetId"), $"Recipe: {made}", ThingKind.Unlock);
            }
        }
    }

    private void ReadSlots(Dictionary<long, GameThing> things)
    {
        JsonNode? loadout = _library.Find("loadout.json")?.Root;
        foreach ((string name, JsonNode? id) in JsonEdit.Group(loadout, "branches") ?? [])
        {
            Add((long)(JsonEdit.Number(id) ?? 0), Words.OfMember(name));
        }

        Add(JsonEdit.Id(loadout, "frameSlot"), "Augment slot");
        JsonNode? stash = _library.Find("stash.json")?.Root;
        Add(JsonEdit.Id(stash, "stashSlot"), "Stash");
        Add(JsonEdit.Id(stash, "bonusStashSlot"), "Bonus stash");
        foreach (JsonObject definition in JsonEdit.Objects(stash, "definitions"))
        {
            if (JsonEdit.Number(JsonEdit.Group(definition, "slotConfig"), "numberOfSlots") is { } slots)
            {
                Add(JsonEdit.Id(definition, "gameAssetId"), string.Create(CultureInfo.InvariantCulture, $"Stash with {slots:0} slots"));
            }
        }

        JsonNode? workshop = _library.Find("workshop.json")?.Root;
        Add(JsonEdit.Id(workshop, "root"), "Workshop");
        Add(JsonEdit.Id(workshop, "roomSlot"), "Workshop room slot");
        Add(JsonEdit.Id(workshop, "room"), "Workshop room");
        return;

        void Add(long id, string name)
        {
            if (id != 0)
            {
                things.TryAdd(id, new GameThing(id, null, name, ThingKind.Slot));
            }
        }
    }
}
