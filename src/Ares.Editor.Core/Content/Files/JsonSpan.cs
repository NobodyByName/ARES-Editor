using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>Where a JSON value stands in a file's text, with the value itself and the places of what it holds.</summary>
internal sealed class JsonSpan
{
    private JsonSpan(int start, int end, JsonNode? value, IReadOnlyList<JsonSpanChild> children)
    {
        Start = start;
        End = end;
        Value = value;
        Children = children;
    }

    /// <summary>Position of the value's first character.</summary>
    public int Start { get; }

    /// <summary>Position after the value's last character.</summary>
    public int End { get; }

    /// <summary>The value as it was read.</summary>
    public JsonNode? Value { get; }

    /// <summary>The members or entries, in file order; empty for a plain value.</summary>
    public IReadOnlyList<JsonSpanChild> Children { get; }

    /// <summary>Finds the places of a whole document.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="root">The value the text parses to.</param>
    /// <returns>The place of the root value.</returns>
    /// <exception cref="JsonException">The text does not match the value.</exception>
    public static JsonSpan Of(string text, JsonNode? root)
    {
        int position = SkipSpace(text, 0);
        return Read(text, ref position, root);
    }

    private static JsonSpan Read(string text, ref int position, JsonNode? value)
    {
        int start = position;
        switch (value)
        {
            case JsonObject members:
                return new JsonSpan(start, ReadObject(text, ref position, members, out List<JsonSpanChild> named), value, named);
            case JsonArray entries:
                return new JsonSpan(start, ReadArray(text, ref position, entries, out List<JsonSpanChild> listed), value, listed);
            default:
                position = text[position] == '"' ? EndOfString(text, position) : EndOfToken(text, position);
                return new JsonSpan(start, position, value, []);
        }
    }

    private static int ReadObject(string text, ref int position, JsonObject members, out List<JsonSpanChild> children)
    {
        children = [];
        position = SkipSpace(text, position + 1);
        while (text[position] != '}')
        {
            int start = position;
            int endOfName = EndOfString(text, position);
            string name = JsonSerializer.Deserialize<string>(text.AsSpan(start, endOfName - start))!;
            position = SkipSpace(text, SkipSpace(text, endOfName) + 1);
            children.Add(new JsonSpanChild(name, start, Read(text, ref position, members[name])));
            position = SkipSpace(text, position);
            if (text[position] == ',')
            {
                position = SkipSpace(text, position + 1);
            }
        }

        return ++position;
    }

    private static int ReadArray(string text, ref int position, JsonArray entries, out List<JsonSpanChild> children)
    {
        children = [];
        position = SkipSpace(text, position + 1);
        while (text[position] != ']')
        {
            int start = position;
            children.Add(new JsonSpanChild(null, start, Read(text, ref position, entries[children.Count])));
            position = SkipSpace(text, position);
            if (text[position] == ',')
            {
                position = SkipSpace(text, position + 1);
            }
        }

        return ++position;
    }

    private static int SkipSpace(string text, int position)
    {
        while (position < text.Length && (text[position] is ' ' or '\n' or '\r' or '\t' or '\uFEFF'))
        {
            position++;
        }

        return position;
    }

    private static int EndOfString(string text, int position)
    {
        for (int index = position + 1; index < text.Length; index++)
        {
            switch (text[index])
            {
                case '\\':
                    index++;
                    break;
                case '"':
                    return index + 1;
            }
        }

        throw new JsonException("A text has no end.");
    }

    private static int EndOfToken(string text, int position)
    {
        while (position < text.Length && text[position] is not (',' or '}' or ']' or ' ' or '\n' or '\r' or '\t'))
        {
            position++;
        }

        return position;
    }
}

/// <summary>A member or entry of a <see cref="JsonSpan"/>.</summary>
/// <param name="Name">The member's name, or null for an entry of a list.</param>
/// <param name="Start">Position of its first character: the name's, or the value's.</param>
/// <param name="Span">The place of its value.</param>
internal sealed record JsonSpanChild(string? Name, int Start, JsonSpan Span);
