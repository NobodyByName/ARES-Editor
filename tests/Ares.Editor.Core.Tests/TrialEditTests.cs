using System.Globalization;
using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Tests;

/// <summary>The Trials: what their tab changes, and that saving writes only that.</summary>
public sealed class TrialEditTests : IDisposable
{
    private const long Week = 7 * 86400;

    private readonly TemporaryFolder _folder = new();

    public TrialEditTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder.Path, "gamedata"));
        _folder.Write("gamedata/map-conditions.json", """[{ "name": "Harvest Season ", "identifier": "Online.RoundConfiguration.HarvestSeason", "assetId": 77 }]""");
        _folder.Write("content/trials.json", """
            { "enabled": true, "level": 15, "idleSteps": 1, "seasonSteps": 2, "rewards": { "oneStar": [{ "item": 1, "weight": 1 }] },
              "seasons": [
                { "id": 1, "startAt": 0, "endAt": 1209600, "windows": [{ "id": 11, "startAt": 0, "endAt": 600000 }, { "id": 12, "startAt": 604800, "endAt": 1206000 }] },
                { "id": 2, "startAt": 1300000, "endAt": 1900000, "windows": [{ "id": 21, "startAt": 1300000, "endAt": 1890000 }] }],
              "ranks": [
                { "id": 101, "seasonId": 1, "index": 0, "shares": [{ "share": 0.3, "up": 1 }, { "share": 0.7, "up": 0 }] },
                { "id": 201, "seasonId": 2, "index": 0, "shares": [{ "share": 0.3, "up": 1 }, { "share": 0.6, "up": 0 }] }, { "id": 202, "seasonId": 2, "index": 1, "shares": [{ "share": 1, "up": 0 }] }],
              "trials": [
                { "id": 1001, "windowId": 11, "type": "Damage", "parameters": { "Target": "5" }, "multiplier": 2, "stars": [{ "points": 10, "reward": "oneStar" }, { "points": 20, "reward": "oneStar" }] },
                { "id": 1002, "windowId": 12, "type": "Damage", "parameters": {}, "multiplier": 2, "stars": [{ "points": 10, "reward": "oneStar" }, { "points": 10, "reward": "oneStar" }] },
                { "id": 1003, "windowId": 21, "type": "Interact", "parameters": {}, "multiplier": 2, "stars": [{ "points": 10, "reward": "oneStar" }] }] }
            """);
        _folder.Write("content/trial-texts.json", """
            { "en": { "trials": { "1001": { "description": "One" }, "1002": { "description": "Two" }, "1003": { "description": "Three" } }, "ranks": { "101": { "title": "Low" }, "201": { "title": "Low" }, "202": { "title": "High" } } },
              "pt-BR": { "trials": { "1003": { "description": "Três" } } } }
            """);
        _folder.Write("content/codex.json", """
            { "categories": [{ "id": 1, "subCategories": [{ "id": 2, "entries": [
              { "id": 3, "blocks": [{ "textEntries": [{ "id": 4, "unlockObjective": { "type": "Damage", "parameters": [{ "name": "Target", "value": "5" }] } }, { "id": 6, "unlockObjective": { "type": "Ping", "parameters": [{ "name": "Target", "value": "8" }] } }] }] }] }] }] }
            """);
        _folder.Write("content/codex-texts.json", """{ "en": { "3": { "title": "Wasp" } } }""");
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Trials_change_places_without_changing_themselves()
    {
        ContentFile file = Library().Require(TrialEdit.FileName);
        TrialEdit.Exchange(Trial(file, 1001), Trial(file, 1003));
        file.Touch();

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{ "trials": [{ "id": 1001, "windowId": 21 }, { "id": 1003, "windowId": 11 }] }"""), JsonNode.Parse(file.ToChangesText()!)));
        Saves(file);
    }

    [Fact]
    public void A_copied_Trial_brings_its_words_and_a_removed_one_takes_them_along()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(TrialEdit.FileName);
        ContentFile texts = library.Require(TrialEdit.TextsFileName);
        TrialEdit edit = new(library);

        JsonObject copy = edit.Copy(Trial(file, 1003), TrialEdit.Weeks(TrialEdit.Seasons(file.Root)[0])[0]);
        Assert.Equal([1001, Id(copy)], TrialEdit.ByWeek(file.Root)[11].Select(Id));
        Assert.Equal(["Three", "Três"], ((string[])["en", "pt-BR"]).Select(language => TextEdit.Get(texts.Root, language, ["trials", TrialEdit.Key(copy), "description"])));

        edit.Remove(Trial(file, 1003));
        Assert.Equal([null, null], ((string[])["en", "pt-BR"]).Select(language => TextEdit.Get(texts.Root, language, ["trials", "1003", "description"])));
        Saves(file);
        Saves(texts);
    }

    [Fact]
    public void A_new_week_follows_the_last_one_and_has_its_Trials()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(TrialEdit.FileName);

        JsonObject week = new TrialEdit(library).AddWeek();

        JsonObject season = TrialEdit.Seasons(file.Root)[1];
        Assert.Equal((1_300_000 + Week, 1_890_000 + Week, 1_900_000 + Week), (JsonEdit.Number(week, "startAt"), JsonEdit.Number(week, "endAt"), JsonEdit.Number(season, "endAt")));
        Assert.Single(TrialEdit.ByWeek(file.Root)[Id(week)]);
        Accepted(library);
        Saves(file);
    }

    [Fact]
    public void A_new_season_is_a_copy_after_the_last_one_and_goes_with_all_it_has()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(TrialEdit.FileName);
        ContentFile texts = library.Require(TrialEdit.TextsFileName);
        TrialEdit edit = new(library);

        JsonObject season = edit.AddSeason();
        Assert.Equal(1_300_000 + Week, JsonEdit.Number(season, "startAt"));
        Assert.Equal([0, 1], TrialEdit.RanksOf(file.Root, season).Select(rank => JsonEdit.Number(rank, "index") ?? -1));
        Assert.Equal("High", TextEdit.Get(texts.Root, "en", ["ranks", TrialEdit.Key(TrialEdit.RanksOf(file.Root, season)[1]), "title"]));
        Accepted(library);

        edit.RemoveSeason(TrialEdit.Seasons(file.Root)[1]);
        Assert.Equal([1, Id(season)], TrialEdit.Seasons(file.Root).Select(Id));
        Accepted(library);
        Saves(file);
        Saves(texts);
    }

    [Fact]
    public void Ranks_keep_every_place_once()
    {
        ContentLibrary library = Library();
        ContentFile file = library.Require(TrialEdit.FileName);
        JsonObject season = TrialEdit.Seasons(file.Root)[1];
        TrialEdit edit = new(library);

        edit.AddRank(TrialEdit.RanksOf(file.Root, season)[0]);
        Assert.Equal(["Low", "Low", "High"], TrialEdit.RanksOf(file.Root, season).Select(rank => TextEdit.Get(library.Require(TrialEdit.TextsFileName).Root, "en", ["ranks", TrialEdit.Key(rank), "title"])));
        edit.Remove(TrialEdit.RanksOf(file.Root, season)[0]);

        Assert.Equal([0, 1], TrialEdit.RanksOf(file.Root, season).Select(rank => JsonEdit.Number(rank, "index") ?? -1));
        Accepted(library);
        Saves(file);
    }

    [Fact]
    public void The_weeks_come_round_again_on_their_own_day()
    {
        JsonNode root = Library().Require(TrialEdit.FileName).Root;

        Assert.Null(TrialEdit.Current(root, DateTimeOffset.FromUnixTimeSeconds(-1)));
        Assert.Equal((12, 0), Now(1_210_000));
        Assert.Equal((21, 0), Now(1_300_000));
        Assert.Equal((21, 0), Now((4 * Week) - 1));
        Assert.Equal((11, 4 * Week), Now(4 * Week));
        return;

        (long, long) Now(long seconds)
        {
            (JsonObject Week, long Later) current = Assert.NotNull(TrialEdit.Current(root, DateTimeOffset.FromUnixTimeSeconds(seconds)));
            return (Id(current.Week), current.Later);
        }
    }

    [Fact]
    public void What_the_server_refuses_is_said()
    {
        ContentFile file = Library().Require(TrialEdit.FileName);
        JsonObject season = TrialEdit.Seasons(file.Root)[0];
        Assert.Equal([true, false, true], JsonEdit.Objects(file.Root, "trials").Select(TrialEdit.StarsRise));
        Assert.Equal([1, 0.9, 1], JsonEdit.Objects(file.Root, "ranks").Select(rank => Math.Round(TrialEdit.SharesOf(rank), 6)));
        Assert.Null(TrialEdit.Problem(file.Root, season));

        JsonEdit.Set(Trial(file, 1002), "windowId", 99);
        Assert.Equal([1002], TrialEdit.WithoutWeek(file.Root).Select(Id));
        Assert.Equal("Every week needs a Trial", TrialEdit.Problem(file.Root, season));
        JsonEdit.Set(TrialEdit.Weeks(season)[1], "startAt", 500_000);
        Assert.Contains("A week has to start after", TrialEdit.Problem(file.Root, season), StringComparison.Ordinal);
        JsonEdit.Set(season, "endAt", 1_000_000);
        Assert.Contains("within their season", TrialEdit.Problem(file.Root, season), StringComparison.Ordinal);
        JsonEdit.Set(season, "endAt", 1_400_000);
        Assert.Contains("before the next one", TrialEdit.Problem(file.Root, season), StringComparison.Ordinal);
        Assert.Contains("after the one before it", TrialEdit.Problem(file.Root, TrialEdit.Seasons(file.Root)[1]), StringComparison.Ordinal);
    }

    [Fact]
    public void Goals_go_by_the_names_the_server_has()
    {
        ContentNames names = Names(Library());

        Assert.Equal([("Wasp", ThingKind.Arc), ("Group #8", ThingKind.Group), ("Anything", ThingKind.Unknown), ("Lush Blooms", ThingKind.Condition)], ((long[])[5, 8, 0, 77]).Select(names.OfGoal).Select(thing => (thing.Name, thing.Kind)));
        Assert.Equal(["Any ARC", "Heavy ammo weapons", "Leg"], ((long[])[414712737, -989972283, 1285824505]).Select(id => names.OfGoal(id).Name));
        Assert.Equal([.. QuestGroups.Enemies.Select(group => group.Id), 5], names.GoalTargets.Select(target => target.Id));
    }

    [Fact]
    public void The_shipped_Trials_are_well_and_what_goals_ask_for_has_a_name()
    {
        RealData.RequireGameData();
        ContentLibrary library = ContentLibrary.Load(Path.GetDirectoryName(RealData.ContentFile(TrialEdit.FileName))!, Path.Combine(_folder.Path, "none"));
        ContentNames names = new(NameBook.Load(RealData.GameDataDirectory!), library);
        JsonObject[] trials = [.. JsonEdit.Objects(library.Require(TrialEdit.FileName).Root, "trials")];

        Accepted(library);
        Assert.DoesNotContain(trials, trial => trial.ContainsKey("mapCondition") && names.Of(JsonEdit.Id(trial, "mapCondition")).Kind != ThingKind.Condition);
        IEnumerable<JsonNode?> given = JsonEdit.Group(library.Require(TrialEdit.FileName).Root, "rewards")!.SelectMany(list => (JsonArray)list.Value!);
        Assert.Empty(given.Select(lot => JsonEdit.Id(lot, "item")).Distinct().Except(names.Holdable.Select(item => item.Id)));

        // Of all that Trials and quests ask for, the server too only lacks the fuel tank of a Firefly.
        Assert.Equal([("ConstructablePart", "-1912995724")], trials.SelectMany(trial => JsonEdit.Group(trial, "parameters") ?? []).Select(parameter => (parameter.Key, Value: parameter.Value?.ToString()))
            .Concat(((JsonArray)library.Require("quests.json").Root).Concat(JsonEdit.Objects(library.Require(ProjectEdit.FileName).Root, "quests")).SelectMany(quest => JsonEdit.Objects(quest, "questObjectiveNodes"))
                .SelectMany(goal => JsonEdit.Objects(JsonEdit.Group(goal, "action"), "parameters")).Select(parameter => (Key: JsonEdit.Text(parameter, "name") ?? string.Empty, Value: JsonEdit.Text(parameter, "value"))))
            .Where(parameter => parameter.Key is "Target" or "Item" or "POIVolume" or "ConstructablePart" or "ARCtoStandOn" or "Instigator" && long.TryParse(parameter.Value, out long id) && names.OfGoal(id).Name.StartsWith("Group #", StringComparison.Ordinal)).Distinct());

        // An ARC that a goal damages is never a mere group.
        foreach (string arc in (string[])["Wasps", "Vaporizers", "ARC Turbines", "Queens", "Hornets"])
        {
            Assert.All(trials.Where(trial => Words(trial) == $"Damage {arc}"), trial => Assert.Equal(ThingKind.Arc, names.OfGoal(long.Parse(JsonEdit.Text(JsonEdit.Group(trial, "parameters"), "Target")!, CultureInfo.InvariantCulture)).Kind));
        }

        return;

        string? Words(JsonObject trial) => TextEdit.Get(library.Require(TrialEdit.TextsFileName).Root, "en", ["trials", TrialEdit.Key(trial), "description"]);
    }

    private static long Id(JsonObject node) => JsonEdit.Id(node, "id");

    private static JsonObject Trial(ContentFile file, long id) => JsonEdit.Objects(file.Root, "trials").Single(trial => Id(trial) == id);

    // What the server asks of the file as a whole.
    private static void Accepted(ContentLibrary library)
    {
        JsonNode root = library.Require(TrialEdit.FileName).Root;
        IReadOnlyList<JsonObject> seasons = TrialEdit.Seasons(root);
        Assert.All(seasons, season => Assert.Null(TrialEdit.Problem(root, season)));
        Assert.All(seasons, season => Assert.Equal(Enumerable.Range(0, TrialEdit.RanksOf(root, season).Count).Select(index => (double)index), TrialEdit.RanksOf(root, season).Select(rank => JsonEdit.Number(rank, "index") ?? -1)));
        Assert.NotEmpty(TrialEdit.RanksOf(root, seasons[^1]));
        Assert.Equal(seasons.SelectMany(TrialEdit.Weeks).Select(Id).Order(), TrialEdit.ByWeek(root).Select(week => week.Key).Order());
        foreach ((string list, string text) in ((string, string)[])[("trials", "description"), ("ranks", "title")])
        {
            JsonObject words = (JsonObject)library.Require(TrialEdit.TextsFileName).Root["en"]![list]!;
            Assert.Equal(JsonEdit.Objects(root, list).Select(TrialEdit.Key).Order(StringComparer.Ordinal), words.Where(entry => JsonEdit.Text(entry.Value, text) is not null).Select(entry => entry.Key).Order(StringComparer.Ordinal));
        }
    }

    // What is saved leads to the same file again when it is read, as the server reads it.
    private void Saves(ContentFile file)
    {
        file.Touch();
        file.Save();
        Assert.False(file.IsDirty);
        Assert.True(JsonNode.DeepEquals(file.Root, Library().Require(file.Name).Root));
    }

    private ContentNames Names(ContentLibrary library) => new(NameBook.Load(Path.Combine(_folder.Path, "gamedata")), library);

    private ContentLibrary Library() => ContentLibrary.Load(Path.Combine(_folder.Path, "content"), Path.Combine(_folder.Path, "my-changes"));
}
