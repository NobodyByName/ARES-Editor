using System.Collections.Frozen;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// How a changes file changes each list of one content file, as ARES-Server merges them (its <c>ContentLists</c>). A list with
/// a key changes entry by entry: the key is the member that tells its entries apart. Any other list is replaced whole.
/// </summary>
/// <remarks>
/// A list is named by its path: <c>$</c> is the file, <c>[]</c> any entry of a list and <c>*</c> any member of an object whose
/// member names are data, such as ARC types. A list without a line here is replaced whole.
/// </remarks>
public sealed class ContentLists
{
    private static readonly ContentLists s_none = new(string.Empty);

    private static readonly FrozenDictionary<string, ContentLists> s_files = new Dictionary<string, ContentLists>
    {
        ["stash.json"] = new("$.definitions gameAssetId"),
        ["loadout.json"] = new("$.definitions gameAssetId"),
        ["workshop.json"] = new("$.definitions gameAssetId"),
        ["unlock-items.json"] = new("$ gameAssetId"),
        ["recipe-unlocks.json"] = new("$ gameAssetId"),
        ["trader-offers.json"] = new("$ offerId"),
        ["envoy-offers.json"] = new("""
            $.weeks             name
            $.weeks[].offers    offerId
            """),
        ["workshop-offers.json"] = new("""
            $                   name
            $[].offers          offerId
            """),
        ["outpost.json"] = new("""
            $.levels            rooms
            $.definitions       gameAssetId
            """),
        ["outpost-offers.json"] = new("""
            $                   name
            $[].offers          offerId
            """),
        ["skin-offers.json"] = new("""
            $                   name
            $[].offers          offerId
            """),
        ["field-crafting.json"] = new("$.recipes offerId"),
        ["field-salvage.json"] = new("$.items offerId"),
        ["scrappy.json"] = new("""
            $.levels            gameAssetId
            $.levels[].finds    offerId
            $.foods             offerId
            $.foods[].extras    gameAssetId
            """),
        ["item-recycling.json"] = new("$ gameAssetId"),
        ["item-repairs.json"] = new("$ gameAssetId"),
        ["item-upgrades.json"] = new("""
            $                   gameAssetId
            $[].upgrades        nextItemGameAssetId
            """),
        ["skill-tree.json"] = new("""
            $.tree.nodes        nodeId
            $.tree.groups       groupId
            """),
        ["quests.json"] = new("""
            $                                           gameAssetId
            $[].questObjectiveNodes                     gameAssetId
            $[].questObjectiveNodes[].action.parameters name
            """),
        ["feats.json"] = new("""
            $.feats                                                     gameAssetId
            $.feats[].questObjectiveNodes                               gameAssetId
            $.feats[].questObjectiveNodes[].action.parameters           name
            $.milestones                                                gameAssetId
            $.milestones[].questObjectiveNodes                          gameAssetId
            $.milestones[].questObjectiveNodes[].action.parameters      name
            """),
        ["reward-passes.json"] = new("""
            $.items                     gameAssetId
            $.passes                    battlePassId
            $.passes[].pages            pageId
            $.passes[].pages[].entries  entryId
            """),
        ["store.json"] = new("""
            $.products                      productId
            $.views                         viewId
            $.views[].sections              sectionId
            $.views[].sections[].entries    entryId
            """),
        ["projects.json"] = new("""
            $.projects                                              id
            $.projects[].phases                                     id
            $.projects[].phases[].steps                             id
            $.projects[].phases[].steps[].goals                     id
            $.quests                                                gameAssetId
            $.quests[].questObjectiveNodes                          gameAssetId
            $.quests[].questObjectiveNodes[].action.parameters      name
            """),
        ["trials.json"] = new("""
            $.seasons               id
            $.seasons[].windows     id
            $.ranks                 id
            $.trials                id
            """),
        ["events.json"] = new("$.events name"),
        ["codex.json"] = new("""
            $.categories                                                                                id
            $.categories[].subCategories                                                                id
            $.categories[].subCategories[].entries                                                      id
            $.categories[].subCategories[].entries[].blocks                                             id
            $.categories[].subCategories[].entries[].blocks[].textEntries                               id
            $.categories[].subCategories[].entries[].blocks[].textEntries[].unlockObjective.parameters  name
            """),
        ["loot-contents.json"] = new("""
            $.tiers             name
            $.tablePools        name
            $.typePools         name
            $.profiles          name
            $.looseItems.pools  name
            """),
        ["loot-rules.json"] = new("$.rules name"),
        ["arc-loot.json"] = new("""
            $.default.guaranteed            item
            $.default.extra                 item
            $.arcs.*.guaranteed             item
            $.arcs.*.extra                  item
            $.arcs.*.otherParts.guaranteed  item
            $.arcs.*.otherParts.extra       item
            """),
        ["arcs/"] = new("""
            $.walking.stance    bone
            $.shockwaves        capability
            $.lasers.choices    capability
            """),
        ["maps/"] = new("$ id"),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private readonly FrozenDictionary<string, string> _keys;
    private readonly FrozenSet<string> _named;

    private ContentLists(string lists)
    {
        _keys = lists.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToFrozenDictionary(parts => parts[0], parts => parts[1], StringComparer.Ordinal);
        _named = _keys.Keys.Where(list => list.Contains(".*", StringComparison.Ordinal))
            .Select(list => list[..list.IndexOf(".*", StringComparison.Ordinal)]).ToFrozenSet(StringComparer.Ordinal);
    }

    /// <summary>The lists of a content file.</summary>
    /// <param name="file">Its path below the content folder, with <c>/</c>.</param>
    /// <returns>The lists.</returns>
    public static ContentLists Of(string file)
    {
        ArgumentNullException.ThrowIfNull(file);
        int slash = file.IndexOf('/', StringComparison.Ordinal);
        return s_files.GetValueOrDefault(slash >= 0 ? file[..(slash + 1)] : file, s_none);
    }

    /// <summary>The member that tells the entries of a list apart, or null when the list is replaced whole.</summary>
    /// <param name="list">The list, in the file it belongs to.</param>
    /// <returns>The member's name, or null.</returns>
    public string? Key(JsonArray list) => Key(PathOf(list));

    /// <summary>The member that tells the entries of the list at a path apart, or null when it is replaced whole.</summary>
    internal string? Key(string path) => _keys.GetValueOrDefault(path);

    /// <summary>The path of a member of the object at a path.</summary>
    internal string Member(string path, string name) => _named.Contains(path) ? $"{path}.*" : $"{path}.{name}";

    /// <summary>The path of a node in its file.</summary>
    private string PathOf(JsonNode node) => node.Parent switch
    {
        null => "$",
        JsonArray list => $"{PathOf(list)}[]",
        { } parent => Member(PathOf(parent), node.GetPropertyName()),
    };
}
