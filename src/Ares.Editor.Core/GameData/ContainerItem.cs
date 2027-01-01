namespace Ares.Editor.Core.GameData;

/// <summary>An item a loot rule may put in a container.</summary>
/// <param name="TechnicalName">The item's technical name (<c>DA_Item_…</c>), as loot rules name it.</param>
/// <param name="DisplayName">The item's in-game name, or null when the item value cache has none.</param>
/// <param name="MaxStack">The largest stack of the item.</param>
public sealed record ContainerItem(string TechnicalName, string? DisplayName, int MaxStack)
{
    // ARES-Server ItemCategory values of the categories with gameplay of their own.
    private const int Launcher = 0;
    private const int Rifle = 1;
    private const int Armor = 10;
    private const int MeleeWeapon = 15;
    private const int Generator = 16;
    private const int Currency = 17;
    private const int MetaItem = 19;
    private const int Unarmed = 20;
    private const int Augment = 21;

    // ARES-Server ItemSupport.NotLoot.
    private static readonly HashSet<string> s_unsupported = new(StringComparer.Ordinal) { "DA_Item_Zipline" };

    /// <summary>
    /// The catalogue items a world loot container can hold, by usable index, as ARES-Server's
    /// <c>LoadoutDefinitions.ContainerItems</c> selects them: the supported items without child slots outside the
    /// categories with gameplay of their own, and every weapon and shield.
    /// </summary>
    internal static List<ContainerItem> Select(List<UsableItemRow> catalogue, List<ItemValueRow> values)
    {
        Dictionary<long, string> names = [];
        foreach (ItemValueRow value in values)
        {
            names.TryAdd(value.AssetId, value.Name);
        }

        return [.. catalogue.Where(IsContainerItem).OrderBy(item => item.UsableIndex)
            .Select(item => new ContainerItem(item.TechnicalName, names.GetValueOrDefault(item.AssetId), item.MaxStack))];
    }

    /// <summary>
    /// The items the default loot roll draws from, by usable index: every container item, and the plain ones among them
    /// (the same instances) as ARES-Server's <c>LoadoutDefinitions.PlainItems</c> selects them: the supported items without
    /// child slots outside the categories with gameplay of their own.
    /// </summary>
    internal static (List<RollItem> Plain, List<RollItem> All) SelectRolled(List<UsableItemRow> catalogue, List<ItemValueRow> values, List<FirearmRow> firearms)
    {
        Dictionary<long, string> names = [];
        foreach (ItemValueRow value in values)
        {
            names.TryAdd(value.AssetId, value.Name);
        }

        Dictionary<string, string?> ammunition = new(StringComparer.Ordinal);
        foreach (FirearmRow firearm in firearms)
        {
            ammunition.TryAdd(firearm.ItemClass, firearm.AmmoType);
        }

        (UsableItemRow Row, RollItem Item)[] items =
        [
            .. catalogue.Where(IsContainerItem).OrderBy(item => item.UsableIndex)
                .Select(item => (item, new RollItem(item.TechnicalName, names.GetValueOrDefault(item.AssetId), item.MaxStack, item.DropTags ?? [],
                    [.. (item.LootPlacements ?? []).Select(placement => new ItemPlacement(placement.SocketTag, placement.ExcludeTags))], item.LootAvoidGroups ?? [],
                    item.ItemClass is { } itemClass ? ammunition.GetValueOrDefault(itemClass) : null))),
        ];
        return ([.. items.Where(entry => IsPlain(entry.Row)).Select(entry => entry.Item)], [.. items.Select(entry => entry.Item)]);
    }

    private static bool IsContainerItem(UsableItemRow item) => item.Category is Launcher or Rifle or Armor || IsPlain(item);

    private static bool IsPlain(UsableItemRow item) =>
        item is { HasChildSlots: false, Category: not (Launcher or Rifle or Armor or Augment or MeleeWeapon or Unarmed or Currency or Generator or MetaItem) }
        && !s_unsupported.Contains(item.TechnicalName);
}
