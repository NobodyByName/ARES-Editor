using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>Reads and changes values of a <see cref="ContentFile"/>, keeping the place of members that exist.</summary>
public static class JsonEdit
{
    /// <summary>A number member, or null when it is missing or not a number.</summary>
    public static double? Number(JsonNode? node, string name) => Number(Member(node, name));

    /// <summary>A number, or null when the node is not one.</summary>
    public static double? Number(JsonNode? node) => node?.GetValueKind() == JsonValueKind.Number ? node.GetValue<double>() : null;

    /// <summary>A whole number member, or 0 when it is missing or not one.</summary>
    public static long Id(JsonNode? node, string name) => Member(node, name) is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out long id) ? id : 0;

    /// <summary>A text member, or null when it is missing or not a text.</summary>
    public static string? Text(JsonNode? node, string name) => Member(node, name) is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    /// <summary>An on/off member; missing means the default.</summary>
    public static bool Flag(JsonNode? node, string name, bool missing = false) => Member(node, name)?.GetValueKind() switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => missing,
    };

    /// <summary>A list member, or null.</summary>
    public static JsonArray? List(JsonNode? node, string name) => Member(node, name) as JsonArray;

    /// <summary>An object member, or null.</summary>
    public static JsonObject? Group(JsonNode? node, string name) => Member(node, name) as JsonObject;

    /// <summary>The objects of a list member; empty when it is missing.</summary>
    public static IEnumerable<JsonObject> Objects(JsonNode? node, string name) => (List(node, name) ?? []).OfType<JsonObject>();

    /// <summary>Sets a number member; a whole value of a number written with a fraction keeps that style.</summary>
    public static void Set(JsonObject target, string name, double value)
    {
        ArgumentNullException.ThrowIfNull(target);
        JsonNode? before = Member(target, name);
        if (!JsonNumbers.Holds(before, value))
        {
            Put(target, name, JsonNumbers.Create(value, before));
        }
    }

    /// <summary>Sets a text member.</summary>
    public static void Set(JsonObject target, string name, string value) => Put(target, name, JsonValue.Create(value));

    /// <summary>Sets an on/off member.</summary>
    public static void Set(JsonObject target, string name, bool value) => Put(target, name, JsonValue.Create(value));

    /// <summary>Replaces an entry of a list by a number.</summary>
    public static void SetAt(JsonArray list, int index, double value)
    {
        ArgumentNullException.ThrowIfNull(list);
        if (!JsonNumbers.Holds(list[index], value))
        {
            list[index] = JsonNumbers.Create(value, list[index]);
        }
    }

    /// <summary>A new number node.</summary>
    public static JsonNode New(double value) => JsonNumbers.Create(value);

    /// <summary>Sets a member, in its place when it exists, else at the end.</summary>
    private static void Put(JsonObject target, string name, JsonNode? value)
    {
        ArgumentNullException.ThrowIfNull(target);
        int index = target.IndexOf(name);
        if (index >= 0)
        {
            target.SetAt(index, value);
        }
        else
        {
            target.Add(name, value);
        }
    }

    /// <summary>A name no entry of a list has yet: the wanted one, or it with a number.</summary>
    /// <param name="list">The list.</param>
    /// <param name="key">The member that holds an entry's name.</param>
    /// <param name="wanted">The wanted name.</param>
    /// <returns>The name.</returns>
    public static string FreeName(JsonArray list, string key, string wanted)
    {
        ArgumentNullException.ThrowIfNull(list);
        HashSet<string?> taken = [.. list.Select(entry => Text(entry, key))];
        string name = wanted;
        for (int number = 2; taken.Contains(name); number++)
        {
            name = $"{wanted} {number}";
        }

        return name;
    }

    /// <summary>Moves an entry of a list up or down; does nothing at the ends.</summary>
    public static void Move(JsonArray list, int index, int by)
    {
        ArgumentNullException.ThrowIfNull(list);
        int to = index + by;
        if (to < 0 || to >= list.Count)
        {
            return;
        }

        JsonNode? entry = list[index];
        list.RemoveAt(index);
        list.Insert(to, entry);
    }

    private static JsonNode? Member(JsonNode? node, string name) => node is JsonObject target && target.TryGetPropertyValue(name, out JsonNode? value) ? value : null;
}
