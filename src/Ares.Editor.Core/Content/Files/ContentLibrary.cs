namespace Ares.Editor.Core.Content.Files;

/// <summary>Every JSON file of a server's content folder, subfolders included, with the operator's changes on top.</summary>
public sealed class ContentLibrary
{
    // Holds the settings of plugins, which are no content files.
    private const string PluginsFolder = "plugins/";

    // Holds the walks ARCs learned, each with the numbers of its network next to it. There is nothing in them to edit.
    private const string WalksFolder = "walks/";

    private readonly Dictionary<string, ContentFile> _byName;

    private ContentLibrary(string directory, string changesDirectory, List<ContentFile> files)
    {
        Directory = directory;
        ChangesDirectory = changesDirectory;
        Files = files;
        _byName = files.ToDictionary(file => file.Name, StringComparer.Ordinal);
    }

    /// <summary>The content folder.</summary>
    private string Directory { get; }

    /// <summary>The folder with the operator's changes, where saving writes; it may not exist yet.</summary>
    public string ChangesDirectory { get; }

    /// <summary>The files, by name.</summary>
    public IReadOnlyList<ContentFile> Files { get; }

    /// <summary>The files with unsaved edits.</summary>
    public IEnumerable<ContentFile> Dirty => Files.Where(file => file.IsDirty);

    /// <summary>The files that differ from the shipped ones, unsaved edits included.</summary>
    public IEnumerable<ContentFile> Changed => Files.Where(file => file.IsChanged);

    /// <summary>Reads every JSON file of a content folder but the walks of ARCs, and the changes to them.</summary>
    /// <param name="directory">The folder.</param>
    /// <param name="changesDirectory">The changes folder; it may be missing.</param>
    /// <returns>The library.</returns>
    /// <exception cref="EditorDataException">
    /// The content folder is missing, a file cannot be read or is not JSON, or a changes file does not fit the content.
    /// </exception>
    public static ContentLibrary Load(string directory, string changesDirectory)
    {
        if (!System.IO.Directory.Exists(directory))
        {
            throw new EditorDataException($"The content folder {directory} does not exist.");
        }

        string[] names = NamesIn(directory);
        if (System.IO.Directory.Exists(changesDirectory)
            && NamesIn(changesDirectory).FirstOrDefault(name => !name.StartsWith(PluginsFolder, StringComparison.Ordinal) && !names.Contains(name, StringComparer.Ordinal)) is { } stray)
        {
            throw new EditorDataException($"{Path.Combine(changesDirectory, stray)}: this ARES has no content file {stray}, so ARES-Host refuses it too. Rename or move the file.");
        }

        return new ContentLibrary(directory, changesDirectory, [.. names.Select(name => ContentFile.Load(directory, changesDirectory, name))]);
    }

    /// <summary>A file by name, or null when the server does not have it.</summary>
    /// <param name="name">The path below the content folder, with <c>/</c>.</param>
    /// <returns>The file, or null.</returns>
    public ContentFile? Find(string name) => _byName.GetValueOrDefault(name);

    /// <summary>A file the editor cannot do without.</summary>
    /// <param name="name">The path below the content folder, with <c>/</c>.</param>
    /// <returns>The file.</returns>
    /// <exception cref="EditorDataException">The server does not have it.</exception>
    public ContentFile Require(string name) =>
        Find(name) ?? throw new EditorDataException($"The content file {Path.Combine(Directory, name)} does not exist. ARES ships it in the server's content folder.");

    /// <summary>The files of a subfolder.</summary>
    /// <param name="folder">The folder, without a trailing slash.</param>
    /// <returns>The files, by name.</returns>
    public IEnumerable<ContentFile> In(string folder) => Files.Where(file => file.Name.StartsWith(folder + "/", StringComparison.Ordinal));

    /// <summary>Saves every file with unsaved edits to the changes folder.</summary>
    /// <returns>How many files were written.</returns>
    /// <exception cref="EditorDataException">
    /// The edits of a file cannot be written as changes, and nothing was saved; or a file cannot be written, and those before it are saved.
    /// </exception>
    public int Save()
    {
        ContentFile[] dirty = [.. Dirty];
        foreach (ContentFile file in dirty)
        {
            _ = file.ToChangesText();
        }

        foreach (ContentFile file in dirty)
        {
            file.Save();
        }

        return dirty.Length;
    }

    private static string[] NamesIn(string directory) =>
        [.. System.IO.Directory.EnumerateFiles(directory, "*.json", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(directory, path).Replace('\\', '/'))
            .Where(static name => !name.StartsWith(WalksFolder, StringComparison.Ordinal)).Order(StringComparer.Ordinal)];
}
