namespace Ares.Editor.Core.Paths;

/// <summary>The folders of an ARES server the editor works on.</summary>
/// <param name="ContentDirectory">Full path of the shipped content folder; the editor only reads it.</param>
/// <param name="ChangesDirectory">Full path of the folder with the operator's changes to the content, where the editor saves; it may not exist yet.</param>
/// <param name="GameDataDirectory">Full path of the game data folder ARES-GameDataExtract wrote; the editor only reads it.</param>
/// <param name="ConfigFile">Full path of the <c>ares-host.conf</c> the folders came from, or null when none was used.</param>
public sealed record ServerLocation(string ContentDirectory, string ChangesDirectory, string GameDataDirectory, string? ConfigFile)
{
    /// <summary>File name of ARES-Host's configuration, which ARES-Host looks for in its working folder.</summary>
    public const string ConfigFileName = "ares-host.conf";

    /// <summary>Key of the content folder setting in <see cref="ConfigFileName"/>.</summary>
    public const string ContentDirectoryKey = "content-dir";

    /// <summary>Key of the changes folder setting in <see cref="ConfigFileName"/>.</summary>
    private const string ChangesDirectoryKey = "my-changes-dir";

    /// <summary>Key of the game data folder setting in <see cref="ConfigFileName"/>.</summary>
    public const string GameDataDirectoryKey = "game-data-dir";

    /// <summary>Value ARES-Host uses for <see cref="ContentDirectoryKey"/> when the configuration does not set it.</summary>
    public const string DefaultContentDirectory = "content";

    /// <summary>Value ARES-Host uses for <see cref="ChangesDirectoryKey"/> when the configuration does not set it.</summary>
    private const string DefaultChangesDirectory = "my-changes";

    /// <summary>
    /// Game data folder used when the configuration does not set <see cref="GameDataDirectoryKey"/> (ARES-Host has no
    /// default and requires the setting): <c>gamedata</c>, the folder name the ARES-Server README extracts to.
    /// </summary>
    public const string DefaultGameDataDirectory = "gamedata";

    /// <summary>
    /// Finds the folders of the ARES server in <paramref name="serverDirectory"/> the way ARES-Host does: from the
    /// <see cref="ContentDirectoryKey"/>, <see cref="ChangesDirectoryKey"/> and <see cref="GameDataDirectoryKey"/> settings of its
    /// <see cref="ConfigFileName"/> (relative paths are relative to that file), with <see cref="DefaultContentDirectory"/>,
    /// <see cref="DefaultChangesDirectory"/> and <see cref="DefaultGameDataDirectory"/> when a setting or the whole file is missing.
    /// </summary>
    /// <param name="serverDirectory">The folder ARES-Host runs in (the one holding its configuration).</param>
    /// <returns>The location; the folders are not checked to exist.</returns>
    /// <exception cref="EditorDataException">The folder does not exist, or its configuration cannot be read.</exception>
    public static ServerLocation Resolve(string serverDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(serverDirectory);
        string full = Path.GetFullPath(serverDirectory);
        if (!Directory.Exists(full))
        {
            throw new EditorDataException($"The server folder {full} does not exist.");
        }

        string config = Path.Combine(full, ConfigFileName);
        if (!File.Exists(config))
        {
            return new ServerLocation(Path.Combine(full, DefaultContentDirectory), Path.Combine(full, DefaultChangesDirectory), Path.Combine(full, DefaultGameDataDirectory), null);
        }

        HostConfigFile file = HostConfigFile.Load(config);
        return new ServerLocation(file.GetPath(ContentDirectoryKey, DefaultContentDirectory)!, file.GetPath(ChangesDirectoryKey, DefaultChangesDirectory)!,
            file.GetPath(GameDataDirectoryKey, DefaultGameDataDirectory)!, config);
    }

    /// <summary>A location from folders the operator names directly.</summary>
    /// <param name="contentDirectory">The content folder.</param>
    /// <param name="gameDataDirectory">The game data folder.</param>
    /// <param name="changesDirectory">
    /// The changes folder, or null to find it: the one of the <see cref="ConfigFileName"/> next to either folder that uses this
    /// content folder, else <see cref="DefaultChangesDirectory"/> next to the content folder.
    /// </param>
    /// <returns>The location with full paths.</returns>
    public static ServerLocation FromDirectories(string contentDirectory, string gameDataDirectory, string? changesDirectory = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(contentDirectory);
        ArgumentException.ThrowIfNullOrEmpty(gameDataDirectory);
        string content = Path.TrimEndingDirectorySeparator(Path.GetFullPath(contentDirectory));
        string gameData = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameDataDirectory));
        string changes = string.IsNullOrWhiteSpace(changesDirectory) ? FindChanges(content, gameData) : Path.TrimEndingDirectorySeparator(Path.GetFullPath(changesDirectory));
        return new ServerLocation(content, changes, gameData, null);
    }

    private static string FindChanges(string content, string gameData)
    {
        string beside = Path.GetDirectoryName(content) ?? content;
        foreach (string folder in (string[])[Path.GetDirectoryName(gameData) ?? gameData, beside])
        {
            if (!File.Exists(Path.Combine(folder, ConfigFileName)))
            {
                continue;
            }

            try
            {
                ServerLocation server = Resolve(folder);
                if (Path.TrimEndingDirectorySeparator(server.ContentDirectory) == content)
                {
                    return server.ChangesDirectory;
                }
            }
            catch (EditorDataException)
            {
                // Not a configuration this editor can read, so it says nothing about the folder.
            }
        }

        return Path.Combine(beside, DefaultChangesDirectory);
    }
}
