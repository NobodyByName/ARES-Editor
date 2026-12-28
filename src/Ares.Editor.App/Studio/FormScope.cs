using System.Text.Json.Nodes;
using Ares.Editor.App.Editing;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Names;

namespace Ares.Editor.App.Studio;

/// <summary>What the inputs of a form need: the session, and the content file they edit.</summary>
/// <param name="Session">The session.</param>
/// <param name="File">The file.</param>
public sealed record FormScope(EditorSession Session, ContentFile File)
{
    /// <summary>The names of what the files refer to.</summary>
    public ContentNames Names => Session.Workspace!.Names;

    /// <summary>Call after changing a value of <see cref="File"/>.</summary>
    public void Edited() => Session.ContentEdited(File);

    /// <summary>Changes the file, then tells everyone.</summary>
    /// <param name="change">The change.</param>
    public void Edit(Action change)
    {
        ArgumentNullException.ThrowIfNull(change);
        change();
        Edited();
    }

    /// <summary>A copy of an entry that can stand in the same list: where the server tells entries apart by a name, it gets its own.</summary>
    /// <param name="list">The list.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="adapt">Changes the copy first (a new id), or null.</param>
    /// <returns>The copy, not yet in the list.</returns>
    public JsonObject CopyOf(JsonArray list, JsonObject entry, Action<JsonObject>? adapt = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        JsonObject copy = (JsonObject)entry.DeepClone();
        adapt?.Invoke(copy);
        if (File.Lists.Key(list) is { } key && JsonEdit.Text(copy, key) is { } name)
        {
            JsonEdit.Set(copy, key, JsonEdit.FreeName(list, key, name));
        }

        return copy;
    }

    /// <summary>Every text the file gives a member of a name, for suggestions.</summary>
    /// <param name="member">The member's name.</param>
    /// <returns>The texts, sorted.</returns>
    public IReadOnlyList<string> TextsOf(string member)
    {
        SortedSet<string> texts = new(StringComparer.OrdinalIgnoreCase);
        Collect(File.Root, member, texts);
        return [.. texts];
    }

    private static void Collect(JsonNode? node, string member, SortedSet<string> texts)
    {
        switch (node)
        {
            case JsonObject members:
                foreach ((string name, JsonNode? value) in members)
                {
                    if (name == member)
                    {
                        foreach (JsonNode? entry in (value as JsonArray) ?? [value?.DeepClone()])
                        {
                            if (entry is JsonValue text && text.TryGetValue(out string? found))
                            {
                                texts.Add(found);
                            }
                        }
                    }

                    Collect(value, member, texts);
                }

                break;
            case JsonArray entries:
                foreach (JsonNode? entry in entries)
                {
                    Collect(entry, member, texts);
                }

                break;
        }
    }
}
