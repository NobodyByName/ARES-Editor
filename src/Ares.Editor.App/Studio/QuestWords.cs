using System.Globalization;
using System.Text.Json.Nodes;
using Ares.Editor.App.Editing;
using Ares.Editor.Core.Content.Files;

namespace Ares.Editor.App.Studio;

/// <summary>The English words of quests and their goals, which are in a file of their own for every kind of quest.</summary>
/// <param name="session">The session; its workspace is open.</param>
public sealed class QuestWords(EditorSession session)
{
    private const string FileName = "quest-texts.json";
    private const string Goals = "goals";

    private ContentFile? File => session.Workspace!.Library.Find(FileName);

    /// <summary>The words of a quest.</summary>
    /// <param name="quest">The quest's id.</param>
    /// <returns>The words, or null when it has none.</returns>
    public JsonObject? Of(long quest) => JsonEdit.Group(JsonEdit.Group(File?.Root, TextEdit.English), Key(quest));

    /// <summary>The words of a quest's goals, by goal id.</summary>
    /// <param name="quest">The quest's id.</param>
    /// <returns>The words, or null when it has none.</returns>
    public JsonObject? GoalsOf(long quest) => JsonEdit.Group(Of(quest), Goals);

    /// <summary>Sets a text of a quest.</summary>
    /// <param name="quest">The quest's id.</param>
    /// <param name="member">The text's member name.</param>
    /// <param name="text">The text.</param>
    public void Set(long quest, string member, string? text) => Edit(root => JsonEdit.Set(NodeOf(root, quest), member, text ?? string.Empty));

    /// <summary>Sets the text of a goal.</summary>
    /// <param name="quest">The quest's id.</param>
    /// <param name="goal">The goal's id.</param>
    /// <param name="text">The text.</param>
    public void SetGoal(long quest, long goal, string text) => Edit(root => JsonEdit.Set(Child(Child(NodeOf(root, quest), Goals), Key(goal)), "title", text));

    /// <summary>Removes the texts of goals a quest no longer has.</summary>
    /// <param name="quest">The quest.</param>
    public void RemoveUnused(JsonObject quest)
    {
        if (GoalsOf(JsonEdit.Id(quest, "gameAssetId")) is { } texts)
        {
            Edit(_ => OfferEdit.RemoveUnusedTexts(quest, texts));
        }
    }

    private void Edit(Action<JsonObject> change)
    {
        if (File is not { } file)
        {
            return;
        }

        change((JsonObject)file.Root);
        session.ContentEdited(file);
    }

    private static string Key(long id) => id.ToString(CultureInfo.InvariantCulture);

    private static JsonObject NodeOf(JsonObject root, long quest) => Child(Child(root, TextEdit.English), Key(quest));

    private static JsonObject Child(JsonObject parent, string name)
    {
        if (JsonEdit.Group(parent, name) is { } known)
        {
            return known;
        }

        JsonObject made = [];
        parent[name] = made;
        return made;
    }
}
