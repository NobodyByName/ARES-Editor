using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// One JSON file of the server's content, with the operator's changes on top as the server merges them. Editors change
/// <see cref="Root"/> in place and call <see cref="Touch"/>. Saving never writes the content folder: what differs from the
/// shipped file goes into the file of the same name in the changes folder.
/// </summary>
public sealed class ContentFile
{
    private static readonly UTF8Encoding s_encoding = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonDocumentOptions s_strict = new() { AllowDuplicateProperties = false };

    private string? _changesText;
    private JsonNode? _changes;
    private JsonNode _saved;

    private ContentFile(string name, string path, string changesPath, JsonNode shipped, string? changesText)
    {
        Name = name;
        FilePath = path;
        ChangesPath = changesPath;
        Lists = ContentLists.Of(name);
        Shipped = shipped;
        _changesText = changesText;
        _changes = changesText is null ? null : Parse(changesPath, changesText);
        _saved = Merged(_changes);
        Root = _saved.DeepClone();
        IsChanged = !JsonNode.DeepEquals(Shipped, Root);
    }

    /// <summary>The file's path below the content folder, with <c>/</c> (<c>arcs/wasp.json</c>).</summary>
    public string Name { get; }

    /// <summary>The shipped file's full path.</summary>
    public string FilePath { get; }

    /// <summary>The full path of the operator's changes to it, which may not exist.</summary>
    public string ChangesPath { get; }

    /// <summary>How the server merges each list of the file.</summary>
    public ContentLists Lists { get; }

    /// <summary>The shipped value; do not change it.</summary>
    public JsonNode Shipped { get; }

    /// <summary>The current value: the shipped one with the operator's changes, unsaved edits included.</summary>
    public JsonNode Root { get; private set; }

    /// <summary>Whether <see cref="Root"/> differs from what is saved, as of the last <see cref="Touch"/>.</summary>
    public bool IsDirty { get; private set; }

    /// <summary>Whether <see cref="Root"/> differs from the shipped file, as of the last <see cref="Touch"/>.</summary>
    public bool IsChanged { get; private set; }

    /// <summary>Reads a content file and the operator's changes to it.</summary>
    /// <param name="directory">The content folder.</param>
    /// <param name="changesDirectory">The changes folder; it may be missing.</param>
    /// <param name="name">The path below both.</param>
    /// <returns>The file.</returns>
    /// <exception cref="EditorDataException">A file is missing, cannot be read or is not JSON, or the changes do not fit the content.</exception>
    public static ContentFile Load(string directory, string changesDirectory, string name)
    {
        string path = Path.GetFullPath(Path.Combine(directory, name));
        if (!File.Exists(path))
        {
            throw new EditorDataException($"The content file {path} does not exist. ARES ships it in the server's content folder.");
        }

        string changes = Path.GetFullPath(Path.Combine(changesDirectory, name));
        return new ContentFile(name, path, changes, Parse(path, ReadText(path)), File.Exists(changes) ? ReadText(changes) : null);
    }

    /// <summary>Call after changing <see cref="Root"/>: works out whether the file now differs from the saved and the shipped one.</summary>
    public void Touch()
    {
        IsDirty = !JsonNode.DeepEquals(_saved, Root);
        IsChanged = !JsonNode.DeepEquals(Shipped, Root);
    }

    /// <summary>Discards the unsaved edits.</summary>
    public void Revert()
    {
        Root = _saved.DeepClone();
        Touch();
    }

    /// <summary>Goes back to the shipped file; saving then takes the operator's changes to it away.</summary>
    public void RestoreShipped()
    {
        Root = Shipped.DeepClone();
        Touch();
    }

    /// <summary>The shipped version of a value of <see cref="Root"/>, found as the server finds what a change is about.</summary>
    /// <param name="node">The value.</param>
    /// <returns>The shipped value, or null when the operator added it.</returns>
    public JsonNode? ShippedOf(JsonNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        switch (node.Parent)
        {
            case null:
                return Shipped;
            case JsonObject members:
                return (ShippedOf(members) as JsonObject)?[node.GetPropertyName()];
            default:
                JsonArray list = (JsonArray)node.Parent;
                JsonArray? shipped = ShippedOf(list) as JsonArray;
                return Lists.Key(list) is { } key
                    ? shipped?.FirstOrDefault(entry => JsonNode.DeepEquals((entry as JsonObject)?[key], (node as JsonObject)?[key]))
                    : shipped?.ElementAtOrDefault(list.IndexOf(node));
        }
    }

    /// <summary>The text <see cref="Save"/> would write to <see cref="ChangesPath"/>.</summary>
    /// <returns>The text, or null when nothing differs from the shipped file.</returns>
    /// <exception cref="EditorDataException">The edits cannot be written as changes.</exception>
    public string? ToChangesText() => Written(Changes());

    /// <summary>
    /// Writes the unsaved edits to the changes folder; does nothing without any. When nothing differs from the shipped file
    /// any more, the changes file is deleted.
    /// </summary>
    /// <exception cref="EditorDataException">The edits cannot be written as changes, the file cannot be written, or something else changed it since it was read.</exception>
    public void Save()
    {
        if (!IsDirty)
        {
            return;
        }

        JsonNode? changes = Changes();
        JsonNode merged = Merged(changes);
        if ((File.Exists(ChangesPath) ? ReadText(ChangesPath) : null) != _changesText)
        {
            throw new EditorDataException($"{ChangesPath} was changed outside the editor since it was opened. Nothing was overwritten; reload to get the new version.");
        }

        string? text = Written(changes);
        Write(text);
        _changesText = text;
        _changes = changes;
        _saved = merged;
        if (!JsonNode.DeepEquals(_saved, Root))
        {
            // The server keeps the shipped order and puts what is added last; show it as it will be.
            Root = _saved.DeepClone();
        }

        Touch();
    }

    // The changes that lead from the shipped file to the edited one, checked by merging them again.
    private JsonNode? Changes()
    {
        ContentDiff diff = new(Lists, (place, problem) => new EditorDataException($"{Name}: {place} {problem}."));
        JsonNode? changes = diff.Of(Shipped, Root, _changes);
        return diff.Of(Merged(changes), Root, null) is null
            ? changes
            : throw new EditorDataException($"{Name}: these edits cannot be written as changes to the shipped file. Nothing was saved.");
    }

    private JsonNode Merged(JsonNode? changes)
    {
        JsonNode below = Shipped.DeepClone();
        ContentMerge merge = new(Lists, (place, problem) => new EditorDataException($"{ChangesPath}: {place}: {problem}. ARES-Host refuses this file too; correct or delete the entry."));
        return changes is null ? below : merge.Apply(below, changes) ?? throw new EditorDataException($"{ChangesPath} is empty.");
    }

    private string? Written(JsonNode? changes) => changes is null ? null : _changesText is null ? JsonTextPatcher.Layout(changes) : JsonTextPatcher.Patch(_changesText, changes);

    private void Write(string? text)
    {
        string temporary = ChangesPath + ".tmp";
        try
        {
            if (text is null)
            {
                if (File.Exists(ChangesPath))
                {
                    File.Delete(ChangesPath);
                }

                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ChangesPath)!);
            File.WriteAllText(temporary, text, s_encoding);
            File.Move(temporary, ChangesPath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new EditorDataException($"Cannot write {ChangesPath}: {error.Message}", error);
        }
    }

    private static string ReadText(string path)
    {
        try
        {
            // Not ReadAllText, which drops a byte order mark the file may have.
            return s_encoding.GetString(File.ReadAllBytes(path));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new EditorDataException($"Cannot read {path}: {error.Message}", error);
        }
    }

    private static JsonNode Parse(string path, string text)
    {
        try
        {
            return JsonNode.Parse(text.TrimStart('\uFEFF'), documentOptions: s_strict) ?? throw new JsonException("the file is empty");
        }
        catch (JsonException error)
        {
            throw new EditorDataException($"{path} is not valid JSON: {error.Message}", error);
        }
    }
}
