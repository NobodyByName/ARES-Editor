using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;

namespace Ares.Editor.Core.Tests;

/// <summary>Edits of offers and quests that touch more than one value.</summary>
public sealed class OfferEditTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void The_cost_package_follows_the_cost()
    {
        JsonObject offer = Parse("""{"cost":{"discriminant":"itemAmounts","itemAmounts":[{"gameAssetId":7,"amount":3}]},"costPackage":{"costItems":[]}}""");

        OfferEdit.SyncCostPackage(offer);

        Assert.Equal("""{"costItems":[{"gameAssetId":7,"amount":3,"durability":1}]}""", offer["costPackage"]!.ToJsonString());
    }

    [Fact]
    public void Paying_by_value_empties_the_cost_package()
    {
        JsonObject offer = Parse("""{"cost":{"discriminant":"itemAmounts","itemAmounts":[{"gameAssetId":7,"amount":3}]},"costPackage":{"costItems":[{"gameAssetId":7,"amount":3,"durability":1}]}}""");

        OfferEdit.SetPayment(offer, byValue: true);

        Assert.Equal(OfferEdit.ScrapValue, JsonEdit.Text(JsonEdit.Group(offer, "cost"), "discriminant"));
        Assert.Empty(JsonEdit.List(JsonEdit.Group(offer, "costPackage"), "costItems")!);
    }

    [Fact]
    public void A_copied_goal_follows_the_original_under_a_new_id()
    {
        JsonObject quest = Quest();

        long? copy = OfferEdit.CopyGoal(Library(), quest, 3);

        Assert.NotNull(copy);
        Assert.Equal([2, 3, copy.Value, 4], OfferEdit.ChildrenOf(Goal(quest, 1)!));
        Assert.Equal("Photo", JsonEdit.Text(Goal(quest, copy.Value), "kind"));
    }

    [Fact]
    public void Removing_a_group_of_goals_removes_what_is_in_it()
    {
        JsonObject quest = Quest();

        Assert.True(OfferEdit.RemoveGoal(quest, 4));

        Assert.Equal([2, 3], OfferEdit.ChildrenOf(Goal(quest, 1)!));
        Assert.Null(Goal(quest, 4));
        Assert.Null(Goal(quest, 5));
    }

    [Fact]
    public void Texts_of_removed_goals_go_too()
    {
        JsonObject quest = Quest();
        JsonObject texts = Parse("""{"3":{"title":"Photo"},"5":{"title":"Ping"}}""");
        OfferEdit.RemoveGoal(quest, 4);

        Assert.True(OfferEdit.RemoveUnusedTexts(quest, texts));

        Assert.Equal("""{"3":{"title":"Photo"}}""", texts.ToJsonString());
        Assert.False(OfferEdit.RemoveUnusedTexts(quest, texts));
    }

    [Fact]
    public void The_root_goal_stays()
    {
        JsonObject quest = Quest();

        Assert.False(OfferEdit.RemoveGoal(quest, 1));
        Assert.Null(OfferEdit.CopyGoal(Library(), quest, 1));
        Assert.Equal(5, JsonEdit.Objects(quest, "questObjectiveNodes").Count());
    }

    private static JsonObject Quest() => Parse("""
        {"rootObjectiveGameAssetId":1,"questObjectiveNodes":[
          {"gameAssetId":1,"kind":"SEQUENCE","childGameAssetIds":[2,3,4]},
          {"gameAssetId":2,"kind":"Interact","childGameAssetIds":[]},
          {"gameAssetId":3,"kind":"Photo","childGameAssetIds":[]},
          {"gameAssetId":4,"kind":"ALL_OF","childGameAssetIds":[5]},
          {"gameAssetId":5,"kind":"Ping","childGameAssetIds":[]}]}
        """);

    private static JsonObject Parse(string json) => (JsonObject)JsonNode.Parse(json)!;

    private static JsonObject? Goal(JsonObject quest, long id) => JsonEdit.Objects(quest, "questObjectiveNodes").FirstOrDefault(goal => JsonEdit.Id(goal, "gameAssetId") == id);

    private ContentLibrary Library()
    {
        File.WriteAllText(Path.Combine(_folder.Path, "quests.json"), "[]");
        return ContentLibrary.Load(_folder.Path, Path.Combine(_folder.Path, "my-changes"));
    }
}
