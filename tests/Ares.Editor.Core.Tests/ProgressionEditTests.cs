using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Fields;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Tests;

/// <summary>Reward Passes, projects and the Outpost: what the tabs change, and that saving writes only that.</summary>
public sealed class ProgressionEditTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public ProgressionEditTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder.Path, "gamedata"));
        _folder.Write("gamedata/cosmetics.json", """
            [
              { "assetId": 100, "technicalName": "DA_OI_Outfit_Rail", "displayName": "Caposta", "kind": 1, "tags": ["Character.Slot.Outfit"], "children": [110, 120], "defaultChild": null },
              { "assetId": 110, "technicalName": "DA_OI_Outfit_Rail_Color", "displayName": "", "kind": 2, "tags": ["Character.Slot.Outfit"], "children": [111, 112], "defaultChild": 111 },
              { "assetId": 120, "technicalName": "DA_OI_Outfit_Rail_Bag", "displayName": "", "kind": 2, "tags": ["Character.Slot.Outfit"], "children": [121, 122], "defaultChild": 122 },
              { "assetId": 111, "technicalName": "DA_OI_Outfit_Rail_Color_Grey", "displayName": "Gray", "kind": 0, "tags": ["Character.Slot.Outfit"], "children": [], "defaultChild": null },
              { "assetId": 112, "technicalName": "DA_OI_Outfit_Rail_Color_Red", "displayName": "Red", "kind": 0, "tags": ["Character.Slot.Outfit"], "children": [], "defaultChild": null },
              { "assetId": 121, "technicalName": "DA_OI_Outfit_Rail_Bag_On", "displayName": "On", "kind": 0, "tags": ["Character.Slot.Outfit"], "children": [], "defaultChild": null },
              { "assetId": 122, "technicalName": "DA_OI_Outfit_Rail_Bag_Off", "displayName": "Off", "kind": 0, "tags": ["Character.Slot.Outfit"], "children": [], "defaultChild": null }
            ]
            """);
        _folder.Write("gamedata/usable-items.json", """
            [
              { "assetId": 1, "technicalName": "DA_Item_Lemon", "category": 11 }, { "assetId": 2, "technicalName": "DA_Item_Rifle", "category": 1 },
              { "assetId": 3, "technicalName": "DA_Item_Bench_01", "category": 16 }, { "assetId": 4, "technicalName": "DA_Item_Currency_Old", "category": 17 },
              { "assetId": 5, "technicalName": "DA_Item_Currency_Points", "category": 17 }, { "assetId": 6, "technicalName": "DA_Item_ChairDesign_A", "category": 18 }, { "assetId": 7, "technicalName": "DA_Item_ChairDesign_B", "category": 18 }
            ]
            """);
        _folder.Write("gamedata/item-display-names.json", """[{ "assetId": 6, "name": "Winter Chair Design" }, { "assetId": 7, "name": "Winter Chair Design" }, { "assetId": 31, "name": "Fortuna" }]""");
        _folder.Write("gamedata/emotes.json", """[{ "emotes": [{ "assetId": 20, "technicalName": "DA_Emote_PowerPose_00" }] }]""");
        _folder.Write("gamedata/item-skins.json", """[{ "skins": [{ "assetId": 30, "technicalName": "DA_ItemSkin_Rail", "identity": "Rail", "recipeAssetId": 31, "unlockAssetId": 32, "items": ["DA_Item_Rifle"] }] }]""");
        _folder.Write("content/recipe-unlocks.json", """[{ "gameAssetId": 32 }, { "gameAssetId": 40 }, { "gameAssetId": 41 }, { "gameAssetId": 42 }]""");
        _folder.Write("content/reward-passes.json", """
            { "enabled": true, "pointsFrom": "DA_Item_Currency_Points", "items": [{ "gameAssetId": 50 }], "passes": [
              { "battlePassId": 7, "name": "Winter", "points": "DA_Item_Currency_Points", "startAt": 10, "endAt": 20, "freeItem": 50, "pages": [
                { "pageId": 70, "entries": [
                  { "entryId": 701, "level": 1, "cost": 100, "rewards": [{ "item": 1 }], "shown": [{ "item": 100 }] }, { "entryId": 702, "level": 1, "cost": 0, "rewards": [{ "item": 20 }], "premium": true },
                  { "entryId": 703, "level": 2, "cost": 150, "rewards": [{ "item": 1, "amount": 5 }] }] }] }] }
            """);
        _folder.Write("content/projects.json", """
            { "enabled": true, "projects": [
              { "id": 1000, "startDate": 1, "endDate": 2, "phases": [{ "id": 1001, "steps": [
                { "id": 1002, "goals": [{ "id": 1003, "goalType": "CONTRIBUTE_AMOUNT_OF_ITEMS", "amount": 3, "targetIds": [1], "rewardPackage": { "rewardedItems": [] } }], "rewardPackage": { "rewardedItems": [] } },
                { "id": 1004, "goals": [{ "id": 1005, "goalType": "COMPLETE_QUESTS", "amount": 1, "targetIds": [900], "rewardPackage": { "rewardedItems": [] } }], "rewardPackage": { "rewardedItems": [] } }] }],
                "rewards": { "rewardedItems": [] } },
              { "id": 2000, "startDate": 1, "endDate": 2, "phases": [{ "id": 2001, "steps": [] }], "requirements": { "itemRequirements": [], "projecRequirements": [{ "gameAssetId": 1000 }] } },
              { "id": 3000, "startDate": 1, "endDate": 2, "phases": [{ "id": 3001, "steps": [] }] }],
              "quests": [] }
            """);
        _folder.Write("content/project-texts.json", """
            { "en": { "1000": { "title": "Display", "steps": { "1002": { "title": "Small" }, "1004": { "title": "Large" } } }, "2000": { "title": "Later" }, "3000": { "title": "Alone" } },
              "pt-BR": { "1000": { "title": "Mostra", "steps": { "1002": { "title": "Pequeno" } } } } }
            """);
        _folder.Write("content/outpost.json", """
            { "project": 1000, "levels": [{ "rooms": 1, "rewards": [41] }], "moveIn": { "rewardPackage": { "rewardedItems": [
                { "gameAssetId": 500, "amount": 1, "slots": ["", "1", ""], "aliasInstanceId": "" }, { "gameAssetId": 510, "amount": 1, "slots": [], "aliasInstanceId": "1" }] } },
              "definitions": [
                { "gameAssetId": 500, "itemType": "OutpostRoom", "slotConfig": { "slotAssetIDs": [600, 601, 601] } }, { "gameAssetId": 501, "itemType": "OutpostRoom", "slotConfig": { "slotAssetIDs": [] } },
                { "gameAssetId": 510, "itemType": "OutpostFurniture", "slotConfig": { "slotAssetIDs": [] } }, { "gameAssetId": 511, "itemType": "OutpostFurniture", "slotConfig": { "slotAssetIDs": [600] } },
                { "gameAssetId": 600, "itemType": "OutpostSlot", "slotConfig": { "allowedSlotAssetIds": [501] } }, { "gameAssetId": 601, "itemType": "OutpostSlot", "slotConfig": { "allowedSlotAssetIds": [510, 511] } }] }
            """);
        _folder.Write("content/outpost-offers.json", """
            [{ "name": "Rooms", "offers": [{ "offerId": 1, "title": "Outpost Module B", "cost": [{ "gameAssetId": 41, "amount": 1 }], "rewards": [{ "gameAssetId": 501, "amount": 1 }] }] },
             { "name": "Furniture", "offers": [{ "offerId": 2, "title": "Outpost Chair_01 Craft", "cost": [{ "gameAssetId": 1, "amount": 1 }], "rewards": [{ "gameAssetId": 510, "amount": 1 }], "requiredItems": [{ "gameAssetId": 40, "amount": 1 }] }] },
             { "name": "Furniture designs", "offers": [{ "offerId": 3, "title": "Unlock Chair_01", "cost": [{ "gameAssetId": 6, "amount": 1 }], "rewards": [{ "gameAssetId": 40, "amount": 1 }] }] }]
            """);
    }

    public void Dispose() => _folder.Dispose();

    [Theory]
    [InlineData("reward-passes.json", """{ "passes": [ { "battlePassId": 7, "pages": [ { "pageId": 70, "entries": [ { "entryId": 703, "cost": 50 } ] } ] } ] }""")]
    [InlineData("projects.json", """{ "projects": [ { "id": 1000, "phases": [ { "id": 1001, "steps": [ { "id": 1002, "goals": [ { "id": 1003, "amount": 1 } ] } ] } ] } ] }""")]
    [InlineData("outpost-offers.json", """[ { "name": "Furniture", "offers": [ { "offerId": 2, "title": "Chair" } ] } ]""")]
    [InlineData("outpost.json", """{ "levels": [ { "rooms": 2, "rewards": [] } ], "definitions": [ { "gameAssetId": 510, "itemType": "Chair" } ] }""")]
    public void A_change_names_only_the_entry_it_is_about(string name, string changes)
    {
        ContentFile shipped = Library().Require(name);
        _folder.Write($"my-changes/{name}", changes);

        ContentFile file = Library().Require(name);

        Assert.True(file.IsChanged);
        Assert.Equal(Count(shipped.Root) + Added(name), Count(file.Root));
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(changes), JsonNode.Parse(file.ToChangesText()!)));
        return;

        static int Added(string name) => name == "outpost.json" ? 2 : 0;
        static int Count(JsonNode? node) => node switch { JsonObject members => members.Sum(member => 1 + Count(member.Value)), JsonArray list => list.Sum(Count), _ => 0 };
    }

    [Fact]
    public void Things_go_by_the_names_players_know()
    {
        ContentNames names = Names(Library());

        Assert.Equal(["Caposta", "Caposta · Gray", "Caposta Bag · On"], ((long[])[100, 111, 121]).Select(id => names.Of(id).Name));
        Assert.Equal(["Power Pose", "Fortuna", "Fortuna"], ((long[])[20, 30, 32]).Select(id => names.Of(id).Name));
        Assert.Equal(["Winter Chair", "Recipe: Winter Chair", "Module B", "First room", "Permit for room 2"], ((long[])[510, 40, 501, 500, 41]).Select(id => names.Of(id).Name));
        Assert.Equal(["Winter Reward Pass", "Display", "Unlock #42"], ((long[])[50, 1000, 42]).Select(id => names.Of(id).Name));
    }

    [Fact]
    public void Rewards_are_only_what_the_server_lets_players_have()
    {
        long[] rewards = [.. Names(Library()).Rewards.Select(thing => thing.Id)];

        Assert.Empty(((long[])[1, 2, 5, 20, 32, 40, 50, 100]).Except(rewards));
        Assert.DoesNotContain(rewards, id => id is 3 or 4 or 30 or 110 or 111);
    }

    [Fact]
    public void An_outfit_comes_with_its_colours_and_parts_and_goes_with_them()
    {
        NameBook book = Book();
        JsonArray list = [new JsonObject { ["item"] = 1 }];
        foreach (JsonObject entry in RewardEdit.Of(book, 100))
        {
            list.Add(entry);
        }

        Assert.Equal("""[{"item":1},{"item":100,"parts":[{"item":111},{"item":122}]},{"item":112},{"item":121}]""", list.ToJsonString());
        Assert.Equal(2, RewardEdit.PartsIn(book, list)[(JsonObject)list[1]!].Count());

        RewardEdit.Swap(book, list, (JsonObject)list[1]!, 20);
        Assert.Equal("""[{"item":1},{"item":20}]""", list.ToJsonString());

        RewardEdit.SetAmount((JsonObject)list[0]!, 3);
        RewardEdit.SetAmount((JsonObject)list[1]!, 1);
        Assert.Equal("""[{"item":1,"amount":3},{"item":20}]""", list.ToJsonString());
    }

    [Fact]
    public void A_pass_gets_levels_and_loses_them_without_a_gap()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(RewardPassEdit.FileName);
        JsonObject pass = (JsonObject)file.Root["passes"]![0]!;
        for (int level = 3; level <= 7; level++)
        {
            RewardPassEdit.AddLevel(library, Book(), pass, 1);
        }

        Assert.Equal([6, 1], JsonEdit.Objects(pass, "pages").Select(page => JsonEdit.Objects(page, "entries").Select(RewardPassEdit.LevelOf).Distinct().Count()));
        Assert.Equal(150, JsonEdit.Number(RewardPassEdit.Entries(pass)[^1], "cost"));

        RewardPassEdit.AddPremium(library, Book(), RewardPassEdit.Entries(pass)[^1], 20);
        Assert.Equal((7, true, 0d), (RewardPassEdit.LevelOf(RewardPassEdit.Entries(pass)[^1]), RewardPassEdit.IsPremium(RewardPassEdit.Entries(pass)[^1]), JsonEdit.Number(RewardPassEdit.Entries(pass)[^1], "cost")));

        RewardPassEdit.RemoveLevel(pass, 1);
        Assert.Equal([1, 2, 3, 4, 5, 6], RewardPassEdit.Entries(pass).Select(RewardPassEdit.LevelOf).Distinct());

        RewardPassEdit.SetPoints(pass, 40);
        Assert.Equal([40d, 0d], RewardPassEdit.Entries(pass).Select(entry => JsonEdit.Number(entry, "cost") ?? -1).Distinct());
        Saves(file);
    }

    [Fact]
    public void Changing_what_a_level_gives_lets_the_menu_show_it()
    {
        ContentFile file = Library().Require(RewardPassEdit.FileName);
        RewardPassEdit.ShowWhatItGives(RewardPassEdit.Entries((JsonObject)file.Root["passes"]![0]!)[0]);
        file.Touch();

        Assert.Contains("\"shown\": { \"$remove\": true }", file.ToChangesText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Steps_have_an_English_title_and_take_their_texts_with_them()
    {
        ContentLibrary library = Library();
        ContentFile texts = library.Require(ProjectEdit.TextsFileName);
        JsonObject project = (JsonObject)library.Require(ProjectEdit.FileName).Root["projects"]![0]!;
        ProjectEdit edit = new(library);

        edit.AddStep(project, 2, "Third");
        JsonObject step = ProjectEdit.Steps(project)[^1];
        Assert.Equal("Third", TextEdit.Get(texts.Root, "en", ["1000", "steps", ProjectEdit.Key(step), "title"]));
        Assert.True(ProjectEdit.TakesItems(JsonEdit.Objects(step, "goals").Single()));

        edit.RemoveStep(project, ProjectEdit.Steps(project)[0]);
        Assert.Null(TextEdit.Get(texts.Root, "en", ["1000", "steps", "1002", "title"]));
        Assert.Null(TextEdit.Get(texts.Root, "pt-BR", ["1000", "steps", "1002", "title"]));
        Saves(library.Require(ProjectEdit.FileName));
        Saves(texts);
    }

    [Fact]
    public void A_restored_project_has_the_words_of_its_steps_again()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(ProjectEdit.FileName);
        ContentFile texts = library.Require(ProjectEdit.TextsFileName);
        JsonObject project = (JsonObject)file.Root["projects"]![0]!;
        ProjectEdit edit = new(library);
        edit.AddStep(project, 2, "Third");
        edit.RemoveStep(project, ProjectEdit.Steps(project)[0]);
        TextEdit.Set((JsonObject)texts.Root, "en", ["1000", "steps", "1004", "title"], "Huge");

        edit.Restore(project);

        Assert.Null(file.ToChangesText());
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{ "en": { "1000": { "steps": { "1004": { "title": "Huge" } } } } }"""), JsonNode.Parse(texts.ToChangesText()!)));
        Saves(file);
        Saves(texts);
    }

    [Fact]
    public void A_copied_project_has_ids_and_texts_of_its_own_and_leaves_the_quests()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(ProjectEdit.FileName);
        ContentFile texts = library.Require(ProjectEdit.TextsFileName);

        string made = Assert.NotNull(new ProjectEdit(library).Copy((JsonObject)file.Root["projects"]![0]!)).ToString(System.Globalization.CultureInfo.InvariantCulture);

        JsonObject step = Assert.Single(ProjectEdit.Steps((JsonObject)((JsonArray)file.Root["projects"]!)[^1]!));
        Assert.Equal(("Display (2)", "Small"), (TextEdit.Get(texts.Root, "en", [made, "title"]), TextEdit.Get(texts.Root, "en", [made, "steps", ProjectEdit.Key(step), "title"])));
        Assert.Single((JsonObject)texts.Root["en"]![made]!["steps"]!);
        Saves(file);
        Saves(texts);
    }

    [Fact]
    public void No_project_waits_for_one_that_is_gone_or_for_itself()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(ProjectEdit.FileName);
        JsonObject[] projects = [.. JsonEdit.Objects(file.Root, "projects")];
        Assert.Equal([3000], ProjectEdit.CanFollow(projects[0]).Select(project => JsonEdit.Id(project, "id")));

        new ProjectEdit(library).Remove(projects[0]);

        Assert.Empty((JsonArray)projects[1]["requirements"]!["projecRequirements"]!);
        Assert.Equal(["2000", "3000"], ((JsonObject)library.Require(ProjectEdit.TextsFileName).Root["en"]!).Select(project => project.Key));
        Assert.Empty((JsonObject)library.Require(ProjectEdit.TextsFileName).Root["pt-BR"]!);
        Saves(file);
    }

    [Fact]
    public void Furniture_stands_only_where_its_place_takes_it()
    {
        ContentFile file = Library().Require(OutpostEdit.FileName);
        Assert.Equal([(1, 510L)], Standing());
        Assert.Equal([510, 511], OutpostEdit.FittingAnywhere(file.Root));

        Assert.True(OutpostEdit.Place(file.Root, 511));
        Assert.Equal([(1, 510L), (2, 511L)], Standing());
        Assert.False(OutpostEdit.Place(file.Root, 510));
        Assert.Equal("""[""]""", OutpostEdit.Standing(file.Root)[1].Piece["slots"]!.ToJsonString());

        OutpostEdit.TakeOut(file.Root, OutpostEdit.Standing(file.Root)[0].Piece);
        Assert.Equal([(2, 511L)], Standing());
        OutpostEdit.AddLevel(file.Root);
        Assert.Equal(2, JsonEdit.Number(file.Root["levels"]![1], "rooms"));
        Saves(file);
        return;

        IEnumerable<(int Slot, long Piece)> Standing() => OutpostEdit.Standing(file.Root).Select(place => (place.Slot, JsonEdit.Id(place.Piece, "gameAssetId")));
    }

    [Fact]
    public void A_weapon_goes_with_the_skin_it_wears()
    {
        JsonArray items = (JsonArray)JsonNode.Parse("""
            [{ "gameAssetId": 2, "slots": ["", "a"], "aliasInstanceId": "" }, { "gameAssetId": 30, "slots": [], "aliasInstanceId": "a" }, { "gameAssetId": 1, "slots": [], "aliasInstanceId": "" }]
            """)!;
        JsonObject weapon = (JsonObject)items[0]!;
        Assert.Equal(30, JsonEdit.Id(Assert.Single(PackageEdit.Held(items)[weapon]), "gameAssetId"));
        Assert.Equal([30], Book().SkinsOf(Book().Find("DA_Item_Rifle")!).Select(skin => skin.Id));

        JsonArray without = (JsonArray)items.DeepClone();
        PackageEdit.Remove(without, (JsonObject)without[1]!);
        Assert.Equal("""["",""]""", without[0]!["slots"]!.ToJsonString());

        PackageEdit.Swap(items, weapon, 1);
        Assert.Equal([1, 1], items.Select(item => JsonEdit.Id(item, "gameAssetId")));
    }

    [Fact]
    public void An_empty_text_leaves_the_file()
    {
        JsonObject texts = (JsonObject)JsonNode.Parse("""{ "en": { "1": { "title": "A" } }, "fr": {} }""")!;
        TextEdit.Set(texts, "fr", ["1", "about", "title"], "B");
        Assert.Equal("B", TextEdit.Get(texts, "fr", ["1", "about", "title"]));

        TextEdit.Set(texts, "fr", ["1", "about", "title"], " ");

        Assert.Equal("""{"en":{"1":{"title":"A"}},"fr":{}}""", texts.ToJsonString());
        Assert.Equal((true, true, false), (TextEdit.IsLanguage("fr"), TextEdit.IsLanguage("pt-BR"), TextEdit.IsLanguage("French!")));
    }

    [Fact]
    public void Dates_are_shown_in_UTC()
    {
        Assert.Equal("2026-12-28T00:00", UnixTime.Show(1_798_416_000));
        Assert.Equal(1_798_416_000, UnixTime.Read("2026-12-28T00:00"));
        Assert.Null(UnixTime.Read("soon"));
        DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(1_798_416_000);
        Assert.Equal(["Ended 28 Dec 2026", "Open", "Opens 29 Dec 2026"],
            [UnixTime.State(1, 1_798_416_000, now), UnixTime.State(1, UnixTime.NoEnd, now), UnixTime.State(1_798_502_400, UnixTime.NoEnd, now)]);
    }

    [Fact]
    public void Everything_the_shipped_passes_projects_and_Outpost_name_has_a_name()
    {
        RealData.RequireGameData();
        string content = Path.GetDirectoryName(RealData.ContentFile(RewardPassEdit.FileName))!;
        ContentLibrary library = ContentLibrary.Load(content, Path.Combine(_folder.Path, "none"));
        ContentNames names = new(NameBook.Load(RealData.GameDataDirectory!), library);

        long[] unknown =
        [
            .. ((string[])[RewardPassEdit.FileName, ProjectEdit.FileName, OutpostEdit.OffersFileName]).SelectMany(name => Ids(library.Require(name).Root)).Concat(JsonEdit.Objects(library.Require(OutpostEdit.FileName).Root, "definitions")
                .Where(definition => JsonEdit.Text(definition, "itemType") != "OutpostSlot").Select(definition => JsonEdit.Id(definition, "gameAssetId"))).Distinct().Where(id => names.Of(id).Kind == ThingKind.Unknown),
        ];

        Assert.Empty(unknown);
        return;

        static IEnumerable<long> Ids(JsonNode? node) => node switch
        {
            JsonObject members => members.SelectMany(member => member.Key is "item" or "gameAssetId" or "targetIds" && member.Value is JsonValue ? [JsonEdit.Id(members, member.Key)] : member.Key == "questObjectiveNodes" ? [] : Ids(member.Value)),
            JsonArray list => list.SelectMany(Ids),
            _ => [],
        };
    }

    // What is saved leads to the same file again when it is read, as the server reads it.
    private void Saves(ContentFile file)
    {
        file.Touch();
        file.Save();
        Assert.False(file.IsDirty);
        Assert.True(JsonNode.DeepEquals(file.Root, Library().Require(file.Name).Root));
    }

    private NameBook Book() => NameBook.Load(Path.Combine(_folder.Path, "gamedata"));

    private ContentNames Names(ContentLibrary library) => new(Book(), library);

    private ContentLibrary Library() => ContentLibrary.Load(Path.Combine(_folder.Path, "content"), Path.Combine(_folder.Path, "my-changes"));
}
