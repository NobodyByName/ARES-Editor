using System.Text.Json.Nodes;
using Ares.Editor.App.Editing;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Names;
using Microsoft.AspNetCore.Components;

namespace Ares.Editor.App.Studio;

/// <summary>What every tab has: the session, the tab it is, and its content files.</summary>
public abstract class TabBase : ComponentBase
{
    /// <summary>The session; its workspace is open while a tab shows.</summary>
    [Parameter]
    [EditorRequired]
    public EditorSession Session { get; set; } = null!;

    /// <summary>The tab.</summary>
    [Parameter]
    [EditorRequired]
    public StudioTab Tab { get; set; } = null!;

    /// <summary>Opens other tabs.</summary>
    [Inject]
    protected StudioNavigator Navigator { get; set; } = null!;

    /// <summary>The names of what the files refer to.</summary>
    protected ContentNames Names => Session.Workspace!.Names;

    /// <summary>A content file.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The file, or null when the content folder does not have it.</returns>
    protected ContentFile? File(string name) => Session.Workspace!.Library.Find(name);

    /// <summary>The objects of a file that is a list.</summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The objects.</returns>
    protected IEnumerable<JsonObject> Entries(string name) => (File(name)?.Root as JsonArray ?? []).OfType<JsonObject>();

    /// <summary>Changes a file, then tells everyone.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="change">The change.</param>
    protected void Edit(string name, Action change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (File(name) is not { } file)
        {
            return;
        }

        change();
        Session.ContentEdited(file);
    }
}
