namespace Ares.Editor.App.Studio;

/// <summary>A tab of the editor.</summary>
/// <param name="Key">Its key.</param>
/// <param name="Group">The heading it is listed under.</param>
/// <param name="Icon">An emoji that stands for it.</param>
/// <param name="Title">Its name.</param>
/// <param name="Summary">What it is for, in a few words.</param>
/// <param name="Files">The content files it edits; one ending in <c>/</c> means every file of a folder.</param>
/// <param name="View">The component that shows it.</param>
public sealed record StudioTab(string Key, string Group, string Icon, string Title, string Summary, string[] Files, Type View)
{
    /// <summary>Whether the tab edits a file.</summary>
    /// <param name="file">The file's name.</param>
    /// <returns>True if so.</returns>
    public bool Edits(string file) => Files.Any(name => name == file || (name.EndsWith('/') && file.StartsWith(name, StringComparison.Ordinal)));
}
