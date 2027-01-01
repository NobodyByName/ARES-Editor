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
    // Categories of things that are items to the game but that no player holds: the bare hands, the Raider Tool, stations and counters.
    private const int MeleeCategory = 15;
    private const int StationCategory = 16;
    private const int CurrencyCategory = 17;
    private const int CounterCategory = 19;
    private const int UnarmedCategory = 20;

    private readonly ContentLibrary _library;
    private Dictionary<long, GameThing>? _content;
    private IReadOnlyList<GameThing>? _holdable;
    private IReadOnlyList<GameThing>? _rewards;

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

    /// <summary>The items a player can hold, by name; the server refuses to give or ask for others.</summary>
    public IReadOnlyList<GameThing> Holdable => _holdable ??= [.. HoldableOf(Currencies())];

    /// <summary>What a quest or a project can give, by name: also experience.</summary>
    public IEnumerable<GameThing> QuestRewards => Book.Find("DA_Item_XP_Points") is { } experience ? Rewards.Prepend(experience) : Rewards;

    /// <summary>What a Reward Pass and the store can give, by name: items, cosmetics that are more than a part, emotes and unlocks.</summary>
    public IReadOnlyList<GameThing> Rewards => _rewards ??=
    [
        .. Holdable.Concat(Book.Cosmetics.Where(cosmetic => cosmetic is { IsPart: false, Slot: not null })).Concat(Book.Emotes)
            .Concat(UnlockIds().Select(Of).Where(thing => thing.Kind is ThingKind.Unlock or ThingKind.Cosmetic)).DistinctBy(thing => thing.Id).OrderBy(thing => thing.Name, StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>What a goal can be about, by name: groups of ARCs, single ones, objects and places.</summary>
    public IEnumerable<GameThing> GoalTargets => QuestGroups.Enemies.Concat((_content ??= Read()).Values.Where(thing => thing.Kind == ThingKind.Arc).OrderBy(arc => arc.Name, StringComparer.OrdinalIgnoreCase)).Concat(Book.Targets);

    /// <summary>What a goal can be done with: groups of items, and single ones.</summary>
    public IEnumerable<GameThing> GoalItems => QuestGroups.Items.Concat(Book.Items);

    /// <summary>What a goal names. A group that is not known keeps its number.</summary>
    /// <param name="id">The number, or 0 for anything.</param>
    /// <returns>The thing.</returns>
    public GameThing OfGoal(long id) => id == 0 ? new GameThing(0, null, "Anything", ThingKind.Unknown)
        : QuestGroups.Find(id) ?? (Of(id) is { Kind: not ThingKind.Unknown } known ? known : new GameThing(id, null, string.Create(CultureInfo.InvariantCulture, $"Group #{id}"), ThingKind.Group));

    /// <summary>Call after an edit: what the content names may have changed.</summary>
    public void Refresh() => (_content, _holdable, _rewards) = (null, null, null);

    /// <summary>What an id stands for; something unknown gets its number as its name.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The thing.</returns>
    public GameThing Of(long id) => Book.Find(id) ?? (_content ??= Read()).GetValueOrDefault(id)
        ?? new GameThing(id, null, id == 0 ? "Nothing" : string.Create(CultureInfo.InvariantCulture, $"Unknown #{id}"), ThingKind.Unknown);

    /// <summary>What a technical name stands for; something unknown is named by its words.</summary>
    /// <param name="technicalName">The name.</param>
    /// <returns>The thing.</returns>
    public GameThing Of(string technicalName) => Book.Find(technicalName) ?? new GameThing(0, technicalName, Words.Of(technicalName), ThingKind.Unknown);

    private IEnumerable<GameThing> HoldableOf(HashSet<string> currencies) => Book.Items.Where(item => item.Category switch
    {
        MeleeCategory or StationCategory or CounterCategory or UnarmedCategory => false,
        CurrencyCategory => currencies.Contains(item.TechnicalName ?? string.Empty),
        _ => true,
    });

    // The currencies the server keeps count of.
    private HashSet<string> Currencies()
    {
        HashSet<string> known = [.. Book.MenuCurrencies];
        foreach (string file in (string[])["workshop.json", "feats.json"])
        {
            known.UnionWith((JsonEdit.List(_library.Find(file)?.Root, "currencies") ?? []).Select(currency => currency?.ToString() ?? string.Empty));
        }

        if (_library.Find("reward-passes.json")?.Root is not { } passes)
        {
            return known;
        }

        known.Add(JsonEdit.Text(passes, "pointsFrom") ?? string.Empty);
        known.UnionWith(JsonEdit.Objects(passes, "passes").Select(pass => JsonEdit.Text(pass, "points") ?? string.Empty));
        return known;
    }

    // What an account owns once and in no container.
    private IEnumerable<long> UnlockIds() => ((JsonNode?[])[_library.Find("recipe-unlocks.json")?.Root, _library.Find("unlock-items.json")?.Root, JsonEdit.List(_library.Find("reward-passes.json")?.Root, "items")])
        .OfType<JsonArray>().SelectMany(list => list).Select(item => JsonEdit.Id(item, "gameAssetId")).Where(id => id != 0);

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

        ReadOutpost(things);
        ReadPasses(things);
        foreach ((string id, JsonNode? text) in _library.Find("project-texts.json")?.Root["en"] as JsonObject ?? [])
        {
            AddText(id, text, ThingKind.Project);
        }

        foreach (JsonObject product in StoreEdit.Products(_library.Find(StoreEdit.FileName)?.Root))
        {
            Add(JsonEdit.Id(product, "productId"), JsonEdit.Text(product, "name") ?? "Product", ThingKind.Product);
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
        ReadArcs(things);

        // What nothing asks for has no name of its own.
        foreach (long id in UnlockIds())
        {
            Add(id, string.Create(CultureInfo.InvariantCulture, $"Unlock #{id}"), ThingKind.Unlock);
        }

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

    // The game data has no names for the ARCs that goals count. The Codex does: its entry about one opens by damaging or destroying it.
    private void ReadArcs(Dictionary<long, GameThing> things)
    {
        JsonObject? texts = _library.Find("codex-texts.json")?.Root["en"] as JsonObject;
        foreach (JsonObject entry in JsonEdit.Objects(_library.Find("codex.json")?.Root, "categories").SelectMany(category => JsonEdit.Objects(category, "subCategories")).SelectMany(part => JsonEdit.Objects(part, "entries")))
        {
            if (JsonEdit.Text(JsonEdit.Group(texts, JsonEdit.Id(entry, "id").ToString(CultureInfo.InvariantCulture)), "title") is not { } name)
            {
                continue;
            }

            foreach (JsonObject goal in JsonEdit.Objects(entry, "blocks").SelectMany(block => JsonEdit.Objects(block, "textEntries")).Select(text => JsonEdit.Group(text, "unlockObjective")).OfType<JsonObject>()
                .Where(goal => JsonEdit.Text(goal, "type") is "Damage" or "KillEnemy"))
            {
                string? target = JsonEdit.Objects(goal, "parameters").Where(parameter => JsonEdit.Text(parameter, "name") == "Target").Select(parameter => JsonEdit.Text(parameter, "value")).FirstOrDefault();
                if (long.TryParse(target, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long arc) && arc != 0)
                {
                    things.TryAdd(arc, new GameThing(arc, null, name, ThingKind.Arc));
                }
            }
        }
    }

    private void ReadPasses(Dictionary<long, GameThing> things)
    {
        foreach (JsonObject pass in JsonEdit.Objects(_library.Find("reward-passes.json")?.Root, "passes"))
        {
            string name = JsonEdit.Text(pass, "name") ?? "Reward Pass";
            long itself = JsonEdit.Id(pass, "battlePassId");
            things.TryAdd(itself, new GameThing(itself, null, name, ThingKind.Pass));
            foreach ((string member, string shown) in ((string, string)[])[("freeItem", $"{name} Reward Pass"), ("premiumItem", $"Premium {name} Reward Pass")])
            {
                if (JsonEdit.Id(pass, member) is var id and not 0)
                {
                    things.TryAdd(id, new GameThing(id, null, shown, ThingKind.Unlock));
                }
            }
        }
    }

    // Rooms and furniture have no name in the game data: furniture goes by its design, rooms by the offer that builds them.
    private void ReadOutpost(Dictionary<long, GameThing> things)
    {
        if (_library.Find(OutpostEdit.FileName)?.Root is not { } outpost)
        {
            return;
        }

        ILookup<string?, long> pieces = JsonEdit.Objects(outpost, "definitions").ToLookup(definition => JsonEdit.Text(definition, "itemType"), definition => JsonEdit.Id(definition, "gameAssetId"));
        HashSet<long> rooms = [.. pieces[OutpostEdit.Room]];
        HashSet<long> furniture = [.. pieces[OutpostEdit.Furniture]];
        JsonObject[] offers = [.. (_library.Find(OutpostEdit.OffersFileName)?.Root as JsonArray ?? []).SelectMany(group => JsonEdit.Objects(group, "offers"))];
        Dictionary<long, string> designs = [];
        foreach (JsonObject offer in offers)
        {
            // Two designs share a name, and the book says after a dot what sets each apart.
            if (Book.Find(First(offer, "cost"))?.Name.Split(" · ")[0] is { } design && design.EndsWith(" Design", StringComparison.Ordinal))
            {
                designs.TryAdd(First(offer, "rewards"), design[..^" Design".Length]);
            }
        }

        foreach (JsonObject offer in offers)
        {
            long made = First(offer, "rewards");
            string title = JsonEdit.Text(offer, "title") ?? string.Empty;
            if (furniture.Contains(made))
            {
                long needed = First(offer, "requiredItems");
                string name = designs.GetValueOrDefault(needed) ?? Words.Of(Bare(title));
                Add(made, name, ThingKind.Furniture);
                Add(needed, $"Recipe: {name}", ThingKind.Unlock);
            }
            else if (rooms.Contains(made))
            {
                Add(made, Bare(title), ThingKind.Room);
            }
        }

        foreach (long room in rooms)
        {
            Add(room, "First room", ThingKind.Room);
        }

        foreach (long piece in furniture)
        {
            Add(piece, string.Create(CultureInfo.InvariantCulture, $"Furniture #{piece}"), ThingKind.Furniture);
        }

        foreach (long seller in pieces["NPC"].Concat(pieces["OnlineItem"]))
        {
            Add(seller, "Outpost", ThingKind.Trader);
        }

        // Each level gives what the next room is paid with.
        HashSet<long> paid = [.. offers.Where(offer => rooms.Contains(First(offer, "rewards"))).SelectMany(offer => JsonEdit.Objects(offer, "cost")).Select(item => JsonEdit.Id(item, "gameAssetId"))];
        foreach (JsonObject level in JsonEdit.Objects(outpost, "levels"))
        {
            foreach (long permit in (JsonEdit.List(level, "rewards") ?? []).Select(id => (long)(JsonEdit.Number(id) ?? 0)).Where(paid.Contains))
            {
                Add(permit, string.Create(CultureInfo.InvariantCulture, $"Permit for room {(JsonEdit.Number(level, "rooms") ?? 0) + 1}"), ThingKind.Unlock);
            }
        }

        foreach (JsonObject station in JsonEdit.Objects(_library.Find("workshop.json")?.Root, "definitions"))
        {
            foreach (JsonObject needed in JsonEdit.Objects(JsonEdit.Group(JsonEdit.Group(station, "upgrade"), "requirements"), "itemRequirements"))
            {
                Add(JsonEdit.Id(needed, "gameAssetId"), $"Upgrade: {(Book.Find(JsonEdit.Id(station, "gameAssetId"))?.Name ?? "Station").Split(" · ")[0]} {Words.Roman((int)(JsonEdit.Number(station, "qualityLevel") ?? 0) + 2)}", ThingKind.Unlock);
            }
        }

        return;

        static long First(JsonObject offer, string list) => JsonEdit.Objects(offer, list).Select(item => JsonEdit.Id(item, "gameAssetId")).FirstOrDefault();

        // "Outpost Res_Armchair_01_A Craft" is the title of an offer nobody sees in the game.
        static string Bare(string title) => title.Replace("Outpost ", string.Empty, StringComparison.Ordinal).Replace(" Craft", string.Empty, StringComparison.Ordinal);

        void Add(long id, string name, ThingKind kind)
        {
            if (id != 0)
            {
                things.TryAdd(id, new GameThing(id, null, name, kind));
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
