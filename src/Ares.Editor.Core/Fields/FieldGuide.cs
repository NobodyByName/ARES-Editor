using System.Reflection;
using System.Text.Json;

namespace Ares.Editor.Core.Fields;

/// <summary>What the fields of the content files mean, in the words of ARES-Server's guides.</summary>
public static class FieldGuide
{
    private static readonly Lazy<Dictionary<string, Entry[]>> s_entries = new(Load);

    /// <summary>What a field means, or null when no guide describes it.</summary>
    /// <param name="file">The content file's name (<c>arcs/wasp.json</c>).</param>
    /// <param name="path">The member names that lead to the field, without list positions.</param>
    /// <returns>The text, or null.</returns>
    public static string? Find(string file, IReadOnlyList<string> path)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(path);
        if (path.Count == 0)
        {
            return null;
        }

        string key = file.StartsWith("arcs/", StringComparison.Ordinal) ? "arcs:" + path[0] : file.StartsWith("maps/", StringComparison.Ordinal) ? "maps" : file;
        if (!s_entries.Value.TryGetValue(key, out Entry[]? entries))
        {
            return null;
        }

        // The entry that ends the path best: by the most names of its own, then by the part its table is about.
        Entry? best = null;
        int bestScore = 0;
        foreach (Entry entry in entries)
        {
            if (!EndsWith(path, entry.Field))
            {
                continue;
            }

            int score = (entry.Field.Length * 10) + entry.Context.Count(name => path.Contains(name, StringComparer.Ordinal));
            if (entry.Context.Length > 0 && EndsWith([.. path.Take(path.Count - entry.Field.Length)], entry.Context))
            {
                score += 5;
            }

            if (score > bestScore)
            {
                (best, bestScore) = (entry, score);
            }
        }

        return best?.Text;
    }

    private static bool EndsWith(IReadOnlyList<string> path, string[] end) => end.Length <= path.Count && path.TakeLast(end.Length).SequenceEqual(end, StringComparer.Ordinal);

    private static Dictionary<string, Entry[]> Load()
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("field-guide.json")!;
        Dictionary<string, string[][]> rows = JsonSerializer.Deserialize<Dictionary<string, string[][]>>(stream)!;
        return rows.ToDictionary(file => file.Key, file => file.Value.Select(row => new Entry(Names(row[0]), Names(row[1]), row[2])).ToArray(), StringComparer.Ordinal);
    }

    private static string[] Names(string path) => path.Split('.', StringSplitOptions.RemoveEmptyEntries);

    private sealed record Entry(string[] Context, string[] Field, string Text);
}
