using System.Text.Json.Nodes;
using Ares.Editor.Core.Content;
using Ares.Editor.Core.GameData;
using Ares.Editor.Core.Matching;
using Ares.Editor.Core.Paths;

namespace Ares.Editor.Core.Tests;

/// <summary>Weapons and the ammunition they bring in the estimated contents of type pools and the extra stack.</summary>
public sealed class WeaponRollTests : IDisposable
{
    private const string Firearm = "Item.Drop.Type.Equipment.Weapon.Firearm";
    private const string Ammo = "Item.Drop.Type.Ammo";
    private const string Medium = "DA_Item_MediumAmmo";
    private const string Heavy = "DA_Item_HeavyAmmo";
    private const string MediumRifle = "DA_Item_MediumRifle_01";
    private const string HeavyRifle = "DA_Item_HeavyRifle_01";

    private const string WeaponEntry = $$"""{"dropTag": "{{Firearm}}", "amount": {"min": 1, "max": 1}, "durability": {"min": 60, "max": 100}, "ammo": {"min": 10, "max": 30} }""";

    // Two rifles that never share a container with another firearm, and what each loads.
    private const string ExtraItems = $$"""
        [
          {"usableIndex": 9, "technicalName": "{{Medium}}", "assetId": 20, "category": 11, "maxStack": 80, "hasChildSlots": false, "dropTags": ["{{Ammo}}.Medium"]},
          {"usableIndex": 10, "technicalName": "{{Heavy}}", "assetId": 21, "category": 11, "maxStack": 20, "hasChildSlots": false, "dropTags": ["{{Ammo}}.Heavy"]},
          {"usableIndex": 11, "technicalName": "{{MediumRifle}}", "assetId": 22, "category": 1, "maxStack": 1, "hasChildSlots": true, "itemClass": "/Game/BP_MediumRifle.BP_MediumRifle_C",
           "dropTags": ["{{Firearm}}.MediumAmmo"], "lootAvoidGroups": ["{{Firearm}}"]},
          {"usableIndex": 12, "technicalName": "{{HeavyRifle}}", "assetId": 23, "category": 1, "maxStack": 1, "hasChildSlots": true, "itemClass": "/Game/BP_HeavyRifle.BP_HeavyRifle_C",
           "dropTags": ["{{Firearm}}.HeavyAmmo"], "lootAvoidGroups": ["{{Firearm}}"]}
        ]
        """;

    private const string Spawn = """
        {"chances": {"Socket.LootContainer": 1}, "areaMultipliers": {}, "groupCaps": false, "maxPerGroup": 2, "limiters": false, "limiterDefaults": {"shape": "Sphere", "radius": 1000, "unlimited": true, "limit": 0}, "spawnerClasses": [], "spawnerCount": 1,
         "looseChances": {"Socket.Loot": 1}}
        """;

    private readonly TemporaryFolder _folder = new();

    public WeaponRollTests()
    {
        SyntheticGameData.Write(_folder);
        JsonArray items = (JsonArray)JsonNode.Parse(File.ReadAllText(Path.Combine(_folder.Path, "usable-items.json")))!;
        foreach (JsonNode? item in (JsonArray)JsonNode.Parse(ExtraItems)!)
        {
            items.Add(item!.DeepClone());
        }

        _folder.Write("usable-items.json", items.ToJsonString());
        _folder.Write("firearms.json", $$"""
            [
              {"itemClass": "/Game/BP_MediumRifle.BP_MediumRifle_C", "clipSize": 20, "ammoType": "{{Medium}}"},
              {"itemClass": "/Game/BP_HeavyRifle.BP_HeavyRifle_C", "clipSize": 5, "ammoType": "{{Heavy}}"},
              {"itemClass": "/Game/BP_Tool.BP_Tool_C", "clipSize": 0, "ammoType": null}
            ]
            """);
        _folder.Write("content/" + LootSpawnDocument.FileName, Spawn);
        _folder.Write("content/" + LootRulesDocument.FileName, """{"rules": []}""");
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void The_game_data_gives_each_weapon_its_ammunition()
    {
        RollData roll = Open(TypePool(WeaponEntry)).GameData.Roll;

        Assert.DoesNotContain(roll.Items, item => item.TechnicalName == MediumRifle);
        Assert.Equal((Medium, Heavy), (roll.ContainerItems.Single(item => item.TechnicalName == MediumRifle).Ammunition, roll.ContainerItems.Single(item => item.TechnicalName == HeavyRifle).Ammunition));
        Assert.Null(roll.ContainerItems.Single(item => item.TechnicalName == Medium).Ammunition);
        Assert.All(roll.Items, item => Assert.Contains(roll.ContainerItems, other => ReferenceEquals(item, other)));
    }

    [Fact]
    public void An_entry_with_ammo_gives_one_weapon_and_its_own_ammunition()
    {
        // Three stacks are asked for, but no second weapon joins the first.
        foreach (RolledContents rolled in Rolls(TypePool(WeaponEntry, stacks: 3)))
        {
            Assert.Equal(2, rolled.Stacks.Count);
            (RolledStack weapon, RolledStack ammo) = (rolled.Stacks[0], rolled.Stacks[1]);
            Assert.Equal((Firearm, $"Ammunition: {Firearm}"), (weapon.Group, ammo.Group));
            Assert.Equal(weapon.Item == MediumRifle ? Medium : Heavy, ammo.Item);
            Assert.InRange(ammo.Amount, 10, ammo.Item == Heavy ? 20 : 30);
        }
    }

    [Fact]
    public void An_entry_without_ammo_gives_weapons_alone_and_ignores_the_avoid_groups()
    {
        const string Entry = $$"""{"dropTag": "{{Firearm}}", "amount": {"min": 1, "max": 1} }""";

        Assert.All(Rolls(TypePool(Entry, stacks: 3)), rolled => Assert.Equal([HeavyRifle, MediumRifle], rolled.Stacks.Select(stack => stack.Item).Order(StringComparer.Ordinal)));
    }

    [Fact]
    public void The_ammunition_needs_a_free_slot_and_counts_as_a_stack()
    {
        Assert.All(Rolls(TypePool(WeaponEntry, stacks: 3), slots: 1), rolled => Assert.NotEqual(Medium, Assert.Single(rolled.Stacks).Item));

        // Two stacks are asked for: a weapon and its ammunition are both, so a battery only joins when it came first.
        const string Both = WeaponEntry + """, {"item": "DA_Item_Battery", "amount": {"min": 1, "max": 1}}""";
        RolledContents[] rolls = Rolls(TypePool(Both, stacks: 2));
        Assert.Contains(rolls, rolled => rolled.Stacks.Count == 3);
        Assert.All(rolls, rolled => Assert.Equal(rolled.Stacks[0].Item == "DA_Item_Battery" ? 3 : 2, rolled.Stacks.Count));
    }

    [Fact]
    public void A_weapon_brings_no_ammunition_the_container_already_holds()
    {
        const string Both = WeaponEntry + $$""", {"dropTag": "{{Ammo}}", "amount": {"min": 1, "max": 1} }""";
        RolledContents[] rolls = Rolls(TypePool(Both, stacks: 3));

        Assert.All(rolls, rolled => Assert.Equal(rolled.Stacks.Count, rolled.Stacks.Select(stack => stack.Item).Distinct(StringComparer.Ordinal).Count()));
        Assert.Contains(rolls, rolled => rolled.Stacks.Any(stack => stack.Group == Firearm) && rolled.Stacks.All(stack => stack.Group != $"Ammunition: {Firearm}"));
    }

    [Fact]
    public void The_extra_stack_can_be_a_weapon_with_its_ammunition()
    {
        string contents = Contents("[]", $$"""{"chance": 1, "entries": [{{WeaponEntry}}]}""");

        foreach (RolledContents rolled in Rolls(contents))
        {
            Assert.Equal(["Common", "Rare", $"Extra stack: {Firearm}", $"Ammunition: {Firearm}"], rolled.Stacks.Select(stack => stack.Group));
        }
    }

    [Fact]
    public void Root_excluded_tags_leave_weapons_out_unless_an_entry_names_one()
    {
        string tagged = TypePool(WeaponEntry).Replace("\"excludedDropTags\": []", $"\"excludedDropTags\": [\"{Firearm}\"]", StringComparison.Ordinal);
        string named = tagged.Replace($"\"dropTag\": \"{Firearm}\"", $"\"item\": \"{HeavyRifle}\"", StringComparison.Ordinal);

        Assert.All(Rolls(tagged), rolled => Assert.Empty(rolled.Stacks));
        Assert.All(Rolls(named), rolled => Assert.Equal([HeavyRifle, Heavy], rolled.Stacks.Select(stack => stack.Item)));
    }

    [Fact]
    public void A_profile_can_weight_weapons()
    {
        const string Profile = $$"""{"name": "Heavy only", "tag": "Socket.LootContainer.Tech", "weights": [{"item": "{{MediumRifle}}", "multiplier": 0}, {"dropTag": "{{Firearm}}", "multiplier": 2}]}""";
        string contents = TypePool(WeaponEntry).Replace("\"profiles\": []", $"\"profiles\": [{Profile}]", StringComparison.Ordinal);
        EditorWorkspace workspace = Open(contents);

        Assert.Empty(ContentProfiles.Validate(workspace.Contents, workspace.GameData.Roll));
        Assert.All(Rolls(contents), rolled => Assert.Equal([HeavyRifle, Heavy], rolled.Stacks.Select(stack => stack.Item)));
    }

    [Fact]
    public void Loose_item_sockets_never_hold_weapons()
    {
        const string Pool = $$"""{"name": "Sofas", "tags": ["Socket.Loot.Sofa"], "tableWeight": 0, "entries": [{"dropTag": "{{Firearm}}", "amount": {"min": 1, "max": 1} }]}""";
        EditorWorkspace workspace = Open(TypePool(WeaponEntry).Replace("\"pools\": []", $"\"pools\": [{Pool}]", StringComparison.Ordinal));
        LooseItemRolls rolls = new(workspace.GameData.Roll, workspace.Contents);
        Random random = new(1);

        Assert.All(Enumerable.Range(0, 50), _ => Assert.NotEqual(Firearm, rolls.Roll(SyntheticGameData.LooseTag, LootArea.Unknown, random)?.Group));
    }

    [Fact]
    public void The_odds_show_weapons_and_their_ammunition_apart()
    {
        EditorWorkspace workspace = Open(TypePool(WeaponEntry));
        LootContainer desk = workspace.GameData.Maps[0].Containers.Single(entry => entry.Id == SyntheticGameData.SocketId);
        ContentOdds odds = ContentOdds.ForContainer(workspace.GameData, workspace.Spawn, new ContainerContentRolls(workspace.GameData.Roll, workspace.Contents), desk, workspace.Match(desk));

        Assert.Empty(odds.Problems);
        Assert.Equal([new OddsShare("2", 1)], odds.StackCounts);
        GroupOdds weapons = Assert.Single(odds.Groups, group => group.Group == Firearm);
        GroupOdds ammunition = Assert.Single(odds.Groups, group => group.Group == $"Ammunition: {Firearm}");
        Assert.Equal((1, 1), (weapons.Chance, ammunition.Chance));
        Assert.All(weapons.Items, item => Assert.InRange(item.Chance, 0.47, 0.53));
        Assert.Equal(weapons.Items.Single(item => item.Item == HeavyRifle).Chance, ammunition.Items.Single(item => item.Item == Heavy).Chance);
        Assert.Equal((10, 20), (ammunition.Items.Single(item => item.Item == Heavy).MinAmount, ammunition.Items.Single(item => item.Item == Heavy).MaxAmount));
    }

    private static string TypePool(string entries, int stacks = 1) => Contents(
        $$"""[{"name": "Weapons", "tags": ["Socket.LootContainer.Tech"], "stacks": {"min": {{stacks}}, "max": {{stacks}}}, "entries": [{{entries}}]}]""", """{"chance": 0, "entries": []}""");

    private static string Contents(string typePools, string extraStack) => $$"""
        {
          "excludedDropTags": [],
          "tiers": [
            {"name": "Common", "dropTag": "Item.Drop.Type.Salvage.Material.Common", "weight": 1},
            {"name": "Rare", "dropTag": "Item.Drop.Type.Salvage.Material.Rare", "weight": 1},
            {"name": "Other", "weight": 1}
          ],
          "firstStackTier": "Common",
          "targetStacks": [{"target": 2, "weight": 1}],
          "tablePools": [{"name": "Tech", "tag": "Socket.LootContainer.Tech", "tables": ["StaticValueLootTable_Test"]}],
          "extraStack": {{extraStack}},
          "typePools": {{typePools}},
          "profiles": [],
          "looseItems": {"tables": ["StaticValueLootTable_Test"], "amount": {"min": 1, "max": 1}, "pools": []}
        }
        """;

    private RolledContents[] Rolls(string contents, int slots = 8)
    {
        EditorWorkspace workspace = Open(contents);
        ContainerContentRolls rolls = new(workspace.GameData.Roll, workspace.Contents);
        Random random = new(7);
        return [.. Enumerable.Range(0, 200).Select(_ => rolls.Roll(SyntheticGameData.DrawerTag, SyntheticGameData.Drawer, slots, LootArea.Unknown, random))];
    }

    private EditorWorkspace Open(string contents)
    {
        _folder.Write("content/" + LootContentsDocument.FileName, contents);
        return EditorWorkspace.Open(ServerLocation.FromDirectories(Path.Combine(_folder.Path, "content"), _folder.Path));
    }
}
