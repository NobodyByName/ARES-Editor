using System.Text.Json.Nodes;
using Ares.Editor.Core.Content;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.GameData;
using Ares.Editor.Core.Matching;
using Ares.Editor.Core.Names;
using Ares.Editor.Core.Paths;

namespace Ares.Editor.Core;

/// <summary>
/// Everything the editor works on for one ARES server: its game data (read-only) and its content files, which edits change
/// in memory until they are saved. The loot files also have typed views, over the same values.
/// </summary>
public sealed class EditorWorkspace
{
    private static readonly string[] s_lootFiles = [LootRulesDocument.FileName, LootSpawnDocument.FileName, LootContentsDocument.FileName];

    private EditorWorkspace(ServerLocation location, EditorGameData gameData, ContentLibrary library, LootSpawnDocument spawn)
    {
        Location = location;
        GameData = gameData;
        Library = library;
        Spawn = spawn;
        Rules = LootRulesDocument.From(library.Require(LootRulesDocument.FileName));
        Contents = LootContentsDocument.From(library.Require(LootContentsDocument.FileName));
        Names = new ContentNames(NameBook.Load(location.GameDataDirectory), library);
    }

    /// <summary>The server's folders.</summary>
    public ServerLocation Location { get; }

    /// <summary>The server's game data: build stamp, container types and tag hierarchy, maps and their containers.</summary>
    public EditorGameData GameData { get; }

    /// <summary>Every file of the content folder.</summary>
    public ContentLibrary Library { get; }

    /// <summary>The names of what the content files refer to.</summary>
    public ContentNames Names { get; }

    /// <summary><c>loot-rules.json</c>.</summary>
    public LootRulesDocument Rules { get; private set; }

    /// <summary><c>loot-spawn.json</c>.</summary>
    public LootSpawnDocument Spawn { get; private set; }

    /// <summary><c>loot-contents.json</c>.</summary>
    public LootContentsDocument Contents { get; private set; }

    /// <summary>Reads the game data and the loot content files of a server.</summary>
    /// <param name="location">The server's folders.</param>
    /// <returns>The workspace.</returns>
    /// <exception cref="EditorDataException">A folder or file is missing, unreadable or malformed.</exception>
    public static EditorWorkspace Open(ServerLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        if (!Directory.Exists(location.ContentDirectory))
        {
            throw new EditorDataException($"The content folder {location.ContentDirectory} does not exist.");
        }

        // The game data's unset members take the spawn file's defaults, as on the server.
        ContentLibrary library = ContentLibrary.Load(location.ContentDirectory, location.ChangesDirectory);
        LootSpawnDocument spawn = LootSpawnDocument.From(library.Require(LootSpawnDocument.FileName));
        return new EditorWorkspace(location, EditorGameData.Load(location.GameDataDirectory, spawn.Defaults), library, spawn);
    }

    /// <summary>
    /// Rebuilds the typed views of the loot files; call it after changing one of them through <see cref="Library"/>. When a
    /// file is no longer valid, its last valid view stays.
    /// </summary>
    /// <exception cref="EditorDataException">A loot file is not valid any more.</exception>
    public void RefreshLootViews()
    {
        Spawn = LootSpawnDocument.From(Library.Require(LootSpawnDocument.FileName));
        Rules = LootRulesDocument.From(Library.Require(LootRulesDocument.FileName));
        Contents = LootContentsDocument.From(Library.Require(LootContentsDocument.FileName));
    }

    /// <summary>What the current (possibly unsaved) spawn settings and rules decide for a container.</summary>
    /// <param name="container">A container of one of <see cref="EditorGameData.Maps"/>.</param>
    /// <returns>The match.</returns>
    public ContainerMatch Match(LootContainer container) => LootMatching.Match(container, Spawn, Rules);

    /// <summary>What the current (possibly unsaved) spawn settings and rules decide for a loose item socket.</summary>
    /// <param name="socket">A loose item socket of one of <see cref="EditorGameData.Maps"/>.</param>
    /// <returns>The match.</returns>
    public LooseItemMatch Match(LooseItemSocket socket) => LootMatching.MatchLoose(socket, Spawn, Rules);

    /// <summary>Whether a loot rule is one of the shipped ones, changed or not.</summary>
    /// <param name="rule">A rule of <see cref="Rules"/>.</param>
    /// <returns>False for a rule the operator added.</returns>
    public bool IsShipped(LootRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return Library.Require(LootRulesDocument.FileName).ShippedOf(rule.Node) is not null;
    }

    /// <summary>Saves the content files with unsaved edits to the changes folder.</summary>
    /// <returns>How many files were written.</returns>
    /// <exception cref="EditorDataException">A file cannot be written.</exception>
    public int SaveAll()
    {
        TouchLoot();
        JsonNode[] before = LootRoots();
        int written = Library.Save();
        if (!LootRoots().SequenceEqual(before, ReferenceEqualityComparer.Instance))
        {
            RefreshLootViews();
        }

        return written;
    }

    /// <summary>Works out whether the loot files differ from the saved ones; call it after changing their typed views.</summary>
    public void TouchLoot()
    {
        foreach (string name in s_lootFiles)
        {
            Library.Require(name).Touch();
        }
    }

    private JsonNode[] LootRoots() => [.. s_lootFiles.Select(name => Library.Require(name).Root)];
}
