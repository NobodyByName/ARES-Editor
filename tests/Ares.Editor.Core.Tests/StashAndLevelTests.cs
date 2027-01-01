using System.Text.Json.Nodes;
using Ares.Editor.Core.Content;
using Ares.Editor.Core.Content.Files;

namespace Ares.Editor.Core.Tests;

/// <summary>More stash sizes, and level lists from a curve.</summary>
public sealed class StashAndLevelTests
{
    [Fact]
    public void The_bonus_stash_goes_on_with_its_own_unused_size_at_a_higher_price()
    {
        JsonObject root = Stash();
        JsonObject shipped = Stash();
        StashEdit bonus = StashEdit.Bonus(root);
        Assert.Equal((2, 1, false), (bonus.Sizes().Count, bonus.Spare(), bonus.CanRemoveLast(shipped)));

        Assert.True(bonus.Add());

        Assert.Equal([0, 12, 24], bonus.Sizes().Select(StashEdit.Slots));
        Assert.Equal(75, JsonEdit.Number(bonus.Sizes()[1]["upgrade"]!["cost"], "value"));
        Assert.False(bonus.Add());

        bonus.RemoveLast(shipped);
        Assert.True(JsonNode.DeepEquals(shipped, root));
        bonus.RemoveLast(shipped);
        Assert.True(JsonNode.DeepEquals(shipped, root));
    }

    [Fact]
    public void A_container_of_unknown_size_is_no_stash_size()
    {
        JsonObject root = Stash();
        StashEdit stash = StashEdit.Main(root);

        Assert.Equal(0, stash.Spare());
        Assert.False(stash.Add());
        Assert.True(JsonNode.DeepEquals(Stash(), root));
    }

    [Fact]
    public void A_changed_size_still_knows_the_slots_of_the_game()
    {
        JsonObject root = Stash();
        JsonObject size = StashEdit.Main(root).Sizes()[1];
        JsonEdit.Set(JsonEdit.Group(size, "slotConfig")!, StashEdit.SlotCount, 500);

        Assert.Equal((500, 88), (StashEdit.Slots(size), StashEdit.GameSlots(size, Stash())));
        JsonEdit.Set(size, "gameAssetId", 99);
        Assert.Null(StashEdit.GameSlots(size, Stash()));
    }

    [Fact]
    public void Every_spare_container_of_the_shipped_stash_can_become_a_size()
    {
        JsonObject root = (JsonObject)JsonNode.Parse(File.ReadAllText(RealData.ContentFile("stash.json")))!;
        StashEdit bonus = StashEdit.Bonus(root);
        int spare = bonus.Spare();
        int before = bonus.Sizes().Count;

        while (bonus.Add())
        {
            Assert.True(StashEdit.Slots(bonus.Sizes()[^1]) > StashEdit.Slots(bonus.Sizes()[^2]));
        }

        Assert.True(spare > 0);
        Assert.Equal((before + spare, 0), (bonus.Sizes().Count, bonus.Spare()));
        Assert.Equal(0, StashEdit.Main(root).Spare());
    }

    [Theory]
    [InlineData(LevelCurveShape.Flat)]
    [InlineData(LevelCurveShape.Steady)]
    [InlineData(LevelCurveShape.Steep)]
    [InlineData(LevelCurveShape.Exponential)]
    [InlineData(LevelCurveShape.Wave)]
    [InlineData(LevelCurveShape.LevelsOff)]
    public void Curves_start_and_end_where_asked_and_always_rise(LevelCurveShape shape)
    {
        foreach (double strength in (double[])[0, 0.3, 1])
        {
            long[] totals = LevelCurve.Totals(shape, 75, 5000, 2_816_000, strength, 1000);

            Assert.Equal((75, 5000, 2_816_000), (totals.Length, totals[0], totals[^1]));
            Assert.All(totals.Zip(totals.Skip(1)), pair => Assert.True(pair.Second > pair.First));
        }
    }

    [Fact]
    public void A_total_too_small_for_the_levels_still_rises()
    {
        Assert.Equal([10, 11, 12], LevelCurve.Totals(LevelCurveShape.Steep, 3, 10, 5, 1, 1000));
        Assert.Equal([1], LevelCurve.Totals(LevelCurveShape.Flat, 0, 0, 0, 0, 0));
    }

    private static JsonObject Stash() => (JsonObject)JsonNode.Parse("""
        { "stashSlot": 1, "firstContainer": 10, "bonusStashSlot": 2, "firstBonusContainer": 20, "definitions": [
          { "gameAssetId": 1, "slotConfig": { "allowedSlotAssetIds": [13, 10, 11, 12, 20, 21, 22] } },
          { "gameAssetId": 2, "slotConfig": { "allowedSlotAssetIds": [20, 21, 22] } },
          { "gameAssetId": 10, "baseGameAssetId": 10, "qualityLevel": 0, "slotConfig": { "numberOfSlots": 64 }, "upgrade": { "nextItemGameAssetId": 11,
            "costPackage": { "costItems": [{ "gameAssetId": 5, "amount": 5000, "durability": 1 }] }, "cost": { "discriminant": "itemAmounts", "itemAmounts": [{ "gameAssetId": 5, "amount": 5000 }] } } },
          { "gameAssetId": 11, "baseGameAssetId": 10, "qualityLevel": 1, "slotConfig": { "numberOfSlots": 88 }, "upgrade": { "nextItemGameAssetId": 12,
            "costPackage": { "costItems": [{ "gameAssetId": 5, "amount": 10000, "durability": 1 }] }, "cost": { "discriminant": "itemAmounts", "itemAmounts": [{ "gameAssetId": 5, "amount": 10000 }] } } },
          { "gameAssetId": 12, "baseGameAssetId": 10, "qualityLevel": 2, "slotConfig": { "numberOfSlots": 112 } },
          { "gameAssetId": 20, "baseGameAssetId": 20, "qualityLevel": 0, "slotConfig": { "numberOfSlots": 0 }, "upgrade": { "nextItemGameAssetId": 21,
            "costPackage": { "costItems": [] }, "cost": { "discriminant": "itemScrapValue", "itemIds": [7], "itemTags": [], "value": 50 } } },
          { "gameAssetId": 21, "baseGameAssetId": 20, "qualityLevel": 1, "slotConfig": { "numberOfSlots": 12 } },
          { "gameAssetId": 22, "baseGameAssetId": 20, "qualityLevel": 2, "slotConfig": { "numberOfSlots": 24 } }] }
        """)!;
}
