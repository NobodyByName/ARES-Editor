using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// Writes an edited JSON file so that only what changed looks different: every unchanged value keeps its text, spacing and
/// line breaks included, and what is new is laid out like its neighbours. Files laid out by hand stay readable that way,
/// and a comparison of two versions shows only the edits.
/// </summary>
internal sealed class JsonTextPatcher
{
    private const int LongestInline = 110;

    private static readonly JsonSerializerOptions s_plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Members that tell the entries of a list apart, as the server matches them.
    private static readonly string[] s_identities = ["offerId", "gameAssetId", "nodeId", "groupId", "nextItemGameAssetId", "id", "name", "item", "bone"];

    private readonly string _text;
    private readonly bool _inlineLeaves;
    private readonly bool _compact;
    private readonly StringBuilder _output = new();

    private JsonTextPatcher(string text, JsonSpan root)
    {
        _text = text;
        _inlineLeaves = HasInlineObject(root);
    }

    // For a file without a text of its own yet.
    private JsonTextPatcher()
    {
        _text = string.Empty;
        _compact = true;
    }

    /// <summary>The text of an edited file.</summary>
    /// <param name="text">The file's text before the edits.</param>
    /// <param name="current">The edited value.</param>
    /// <returns>The new text; <paramref name="text"/> itself when nothing changed.</returns>
    /// <exception cref="JsonException">The text is not valid JSON.</exception>
    public static string Patch(string text, JsonNode current)
    {
        JsonNode? before = JsonNode.Parse(text.TrimStart('\uFEFF'));
        if (JsonNode.DeepEquals(before, current) && SameOrder(before, current))
        {
            return text;
        }

        JsonSpan root = JsonSpan.Of(text, before);
        JsonTextPatcher patcher = new(text, root);
        patcher._output.Append(text, 0, root.Start);
        patcher.Write(root, current, 0);
        patcher._output.Append(text, root.End, text.Length - root.End);
        string result = patcher._output.ToString();

        // The layout is a courtesy, the values are not: should they ever differ, the plain layout wins.
        return JsonNode.DeepEquals(JsonNode.Parse(result.TrimStart('\uFEFF')), current)
            ? result
            : current.ToJsonString(new JsonSerializerOptions(s_plain) { WriteIndented = true, NewLine = "\n" }) + "\n";
    }

    /// <summary>The text of a new file: two spaces per level, and what fits on one line on one line.</summary>
    /// <param name="value">The file's value.</param>
    /// <returns>The text.</returns>
    public static string Layout(JsonNode value)
    {
        JsonTextPatcher patcher = new();
        patcher.WriteNew(value, 0, inline: false);
        return patcher._output.Append('\n').ToString();
    }

    // DeepEquals ignores the order of members, which the files keep on purpose.
    private static bool SameOrder(JsonNode? before, JsonNode? current) => (before, current) switch
    {
        (JsonObject old, JsonObject now) => old.Select(member => member.Key).SequenceEqual(now.Select(member => member.Key), StringComparer.Ordinal)
            && old.All(member => SameOrder(member.Value, now[member.Key])),
        (JsonArray old, JsonArray now) => old.Zip(now).All(pair => SameOrder(pair.First, pair.Second)),
        _ => true,
    };

    private void Write(JsonSpan span, JsonNode? current, int depth)
    {
        if (JsonNode.DeepEquals(span.Value, current) && SameOrder(span.Value, current))
        {
            _output.Append(_text, span.Start, span.End - span.Start);
            return;
        }

        switch (current)
        {
            case JsonObject members when span is { Value: JsonObject, Children.Count: > 0 } && members.Count > 0:
                WriteChildren(span, [.. members.Select(member => new Edited(member.Key, member.Value, span.Children.FirstOrDefault(child => child.Name == member.Key)))], depth);
                break;
            case JsonArray entries when span is { Value: JsonArray, Children.Count: > 0 } && entries.Count > 0:
                WriteChildren(span, Pair(span, entries), depth);
                break;
            default:
                WriteNew(current, depth, inline: false);
                break;
        }
    }

    // Writes a changed object or list: known children between their old separators, new ones between copies of the first.
    private void WriteChildren(JsonSpan span, List<Edited> children, int depth)
    {
        IReadOnlyList<JsonSpanChild> old = span.Children;
        string open = _text[span.Start..old[0].Start];
        string close = _text[old[^1].Span.End..span.End];
        bool multiline = open.Contains('\n', StringComparison.Ordinal);
        string separator = multiline ? "," + open[1..] : old.Count > 1 && !Between(old, 1).Contains('\n', StringComparison.Ordinal) ? Between(old, 1) : ", ";
        bool inline = old.Any(child => child.Span.Children.Count > 0 && !Slice(child.Span).Contains('\n', StringComparison.Ordinal));

        _output.Append(open);
        for (int index = 0; index < children.Count; index++)
        {
            Edited child = children[index];
            if (index > 0)
            {
                int position = child.Before is null ? -1 : IndexOf(old, child.Before);
                _output.Append(position > 0 && children[index - 1].Before == old[position - 1] ? Between(old, position) : separator);
            }

            if (child.Before is { } before)
            {
                _output.Append(_text, before.Start, before.Span.Start - before.Start);
                Write(before.Span, child.Value, depth + 1);
                continue;
            }

            if (child.Name is not null)
            {
                _output.Append(JsonSerializer.Serialize(child.Name, s_plain)).Append(": ");
            }

            WriteNew(child.Value, depth + 1, inline || !multiline);
        }

        _output.Append(close);
    }

    private void WriteNew(JsonNode? value, int depth, bool inline)
    {
        if (value is null)
        {
            _output.Append("null");
            return;
        }

        string flat = Flat(value);
        bool leaf = value switch
        {
            JsonObject members => members.All(member => member.Value is not (JsonObject or JsonArray)),
            JsonArray entries => entries.All(entry => entry is not (JsonObject or JsonArray)),
            _ => true,
        };
        if (value is not (JsonObject { Count: > 0 } or JsonArray { Count: > 0 }) || ((inline || (_inlineLeaves && leaf) || (_compact && depth > 0)) && flat.Length <= LongestInline))
        {
            _output.Append(flat);
            return;
        }

        string indent = "\n" + new string(' ', (depth + 1) * 2);
        bool isObject = value is JsonObject;
        _output.Append(isObject ? '{' : '[');
        bool first = true;
        IEnumerable<(string? Name, JsonNode? Value)> children = value is JsonObject named
            ? named.Select(member => ((string?)member.Key, member.Value))
            : ((JsonArray)value).Select(entry => ((string?)null, entry));
        foreach ((string? name, JsonNode? child) in children)
        {
            _output.Append(first ? string.Empty : ",").Append(indent);
            first = false;
            if (name is not null)
            {
                _output.Append(JsonSerializer.Serialize(name, s_plain)).Append(": ");
            }

            WriteNew(child, depth + 1, inline: false);
        }

        _output.Append('\n').Append(' ', depth * 2).Append(isObject ? '}' : ']');
    }

    // One line in the files' own style: { "min": 1, "max": 2 } and [1, 2].
    private static string Flat(JsonNode? value) => value switch
    {
        null => "null",
        JsonObject { Count: 0 } => "{}",
        JsonObject members => "{ " + string.Join(", ", members.Select(member => $"{JsonSerializer.Serialize(member.Key, s_plain)}: {Flat(member.Value)}")) + " }",
        JsonArray entries => "[" + string.Join(", ", entries.Select(Flat)) + "]",
        _ => value.ToJsonString(s_plain),
    };

    // Which old entry each entry of a list was: the unchanged ends first, then equal ones, then those with the same id.
    private static List<Edited> Pair(JsonSpan span, JsonArray entries)
    {
        IReadOnlyList<JsonSpanChild> old = span.Children;
        JsonSpanChild?[] pairs = new JsonSpanChild?[entries.Count];
        int start = 0;
        while (start < old.Count && start < entries.Count && JsonNode.DeepEquals(old[start].Span.Value, entries[start]))
        {
            pairs[start] = old[start];
            start++;
        }

        int tail = 0;
        while (tail < old.Count - start && tail < entries.Count - start && JsonNode.DeepEquals(old[old.Count - 1 - tail].Span.Value, entries[entries.Count - 1 - tail]))
        {
            pairs[entries.Count - 1 - tail] = old[old.Count - 1 - tail];
            tail++;
        }

        List<JsonSpanChild> left = [.. old.Skip(start).Take(old.Count - start - tail)];
        int end = entries.Count - tail;
        bool sameCount = left.Count == end - start;
        for (int index = start; index < end; index++)
        {
            Take(index, left.Find(child => JsonNode.DeepEquals(child.Span.Value, entries[index])));
        }

        for (int index = start; index < end; index++)
        {
            if (pairs[index] is null && entries[index] is JsonObject entry)
            {
                Take(index, left.Find(child => child.Span.Value is JsonObject before && SameIdentity(before, entry)));
            }
        }

        for (int index = start; index < end && sameCount; index++)
        {
            if (pairs[index] is null && left.Count > 0)
            {
                Take(index, left[0]);
            }
        }

        return [.. entries.Select((entry, index) => new Edited(null, entry, pairs[index]))];

        void Take(int index, JsonSpanChild? child)
        {
            if (child is null)
            {
                return;
            }

            pairs[index] = child;
            left.Remove(child);
        }
    }

    private static bool SameIdentity(JsonObject before, JsonObject now)
    {
        string? key = Array.Find(s_identities, name => before.ContainsKey(name) && now.ContainsKey(name));
        return key is not null && JsonNode.DeepEquals(before[key], now[key]);
    }

    private static int IndexOf(IReadOnlyList<JsonSpanChild> children, JsonSpanChild child)
    {
        for (int index = 0; index < children.Count; index++)
        {
            if (ReferenceEquals(children[index], child))
            {
                return index;
            }
        }

        return -1;
    }

    private string Between(IReadOnlyList<JsonSpanChild> children, int index) => _text[children[index - 1].Span.End..children[index].Start];

    private string Slice(JsonSpan span) => _text[span.Start..span.End];

    private bool HasInlineObject(JsonSpan span) =>
        (span is { Value: JsonObject, Children.Count: > 0 } && !Slice(span).Contains('\n', StringComparison.Ordinal))
        || span.Children.Any(child => HasInlineObject(child.Span));

    private sealed record Edited(string? Name, JsonNode? Value, JsonSpanChild? Before);
}
