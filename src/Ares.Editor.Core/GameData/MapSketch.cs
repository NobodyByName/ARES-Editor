using System.Text.Json;

namespace Ares.Editor.Core.GameData;

/// <summary>A map drawn from above in a few lines: where raids take place, its ways out and the paths ARCs patrol.</summary>
/// <param name="Areas">The outlines of the playable areas.</param>
/// <param name="Exits">Where the extraction points are.</param>
/// <param name="Paths">The patrol paths by name.</param>
public sealed record MapSketch(IReadOnlyList<IReadOnlyList<WorldVector>> Areas, IReadOnlyList<WorldVector> Exits, IReadOnlyDictionary<string, IReadOnlyList<WorldVector>> Paths)
{
    /// <summary>Reads a map's sketch; what the game data does not have stays empty.</summary>
    /// <param name="gameDataDirectory">The game data folder.</param>
    /// <param name="world">The map's world name.</param>
    /// <returns>The sketch.</returns>
    public static MapSketch Load(string gameDataDirectory, string world)
    {
        string folder = Path.Combine(gameDataDirectory, "maps", world);
        Dictionary<string, IReadOnlyList<WorldVector>> paths = new(StringComparer.Ordinal);
        foreach (JsonElement row in Rows(folder, "spline-paths.json"))
        {
            if (row.TryGetProperty("name", out JsonElement name) && name.GetString() is { } key)
            {
                paths[key] = Points(row);
            }
        }

        return new MapSketch(
            [.. Rows(folder, "playable-areas.json").Select(Points).Where(points => points.Count > 2)],
            [.. Rows(folder, "extraction-points.json").Where(row => row.TryGetProperty("location", out _)).Select(row => Point(row.GetProperty("location")))],
            paths);
    }

    private static IReadOnlyList<WorldVector> Points(JsonElement row) =>
        row.TryGetProperty("points", out JsonElement points) && points.ValueKind == JsonValueKind.Array ? [.. points.EnumerateArray().Select(Point)] : [];

    private static WorldVector Point(JsonElement point) => new(point.GetProperty("x").GetDouble(), point.GetProperty("y").GetDouble(), point.GetProperty("z").GetDouble());

    private static JsonElement[] Rows(string folder, string file)
    {
        string path = Path.Combine(folder, file);
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            using JsonDocument document = JsonDocument.Parse(stream);
            return document.RootElement.ValueKind == JsonValueKind.Array ? [.. document.RootElement.Clone().EnumerateArray()] : [];
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
