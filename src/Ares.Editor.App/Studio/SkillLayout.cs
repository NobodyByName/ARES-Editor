using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;

namespace Ares.Editor.App.Studio;

/// <summary>Places the nodes of the skill tree: each branch beside the others, its root at the bottom.</summary>
public static class SkillLayout
{
    /// <summary>Where each node goes.</summary>
    /// <param name="tree">The <c>tree</c> of <c>skill-tree.json</c>.</param>
    /// <returns>Column and row by node id.</returns>
    public static Dictionary<long, (double X, double Y)> Place(JsonObject tree)
    {
        Dictionary<long, (double X, double Y)> places = [];
        Dictionary<long, JsonObject> nodes = JsonEdit.Objects(tree, "nodes").ToDictionary(node => JsonEdit.Id(node, "nodeId"));
        Dictionary<long, int> depths = [];
        double left = 0;
        foreach (long root in Links(tree, "rootNodeIds").Where(nodes.ContainsKey))
        {
            List<long> branch = [];
            Visit(nodes, root, 0, depths, branch);
            int widest = branch.GroupBy(id => depths[id]).Max(row => row.Count());
            foreach (IGrouping<int, long> row in branch.GroupBy(id => depths[id]).OrderBy(row => row.Key))
            {
                // Under what leads to them, so that lines cross as little as possible.
                long[] ids = [.. row.OrderBy(id => ParentColumn(nodes[id], places))];
                for (int index = 0; index < ids.Length; index++)
                {
                    places[ids[index]] = (left + ((widest - ids.Length) / 2d) + index, -row.Key);
                }
            }

            left += widest + 0.6;
        }

        foreach (long lost in nodes.Keys.Where(id => !places.ContainsKey(id)).ToArray())
        {
            places[lost] = (left++, 0);
        }

        double top = places.Count == 0 ? 0 : places.Values.Min(place => place.Y);
        return places.ToDictionary(place => place.Key, place => (place.Value.X, place.Value.Y - top));
    }

    /// <summary>A list of node ids, empty when it is null.</summary>
    /// <param name="node">The object that holds it.</param>
    /// <param name="name">Its member name.</param>
    /// <returns>The ids.</returns>
    public static IEnumerable<long> Links(JsonObject node, string name) => (JsonEdit.List(node, name) ?? []).Select(id => (long)(JsonEdit.Number(id) ?? 0));

    // A node sits above the last of the nodes that lead to it. The branch gets the nodes no other branch has yet.
    private static void Visit(Dictionary<long, JsonObject> nodes, long id, int depth, Dictionary<long, int> depths, List<long> branch)
    {
        if (!nodes.TryGetValue(id, out JsonObject? node) || (depths.TryGetValue(id, out int known) && known >= depth) || depth > nodes.Count)
        {
            return;
        }

        if (depths.TryAdd(id, depth))
        {
            branch.Add(id);
        }

        depths[id] = depth;
        foreach (long child in Links(node, "childNodeIds"))
        {
            Visit(nodes, child, depth + 1, depths, branch);
        }
    }

    private static double ParentColumn(JsonObject node, Dictionary<long, (double X, double Y)> places) =>
        Links(node, "parentNodeIds").Where(places.ContainsKey).Select(parent => places[parent].X).DefaultIfEmpty(0).Average();
}
