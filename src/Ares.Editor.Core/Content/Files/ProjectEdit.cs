using System.Globalization;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// Projects, their steps and goals (<c>projects.json</c>) with their words (<c>project-texts.json</c>): the server wants an English
/// title for every project and step, and none for those it does not have.
/// </summary>
/// <param name="library">The content files; both must be there.</param>
public sealed class ProjectEdit(ContentLibrary library)
{
    /// <summary>The file with the projects and their quests.</summary>
    public const string FileName = "projects.json";

    /// <summary>The file with their words.</summary>
    public const string TextsFileName = "project-texts.json";

    /// <summary>The member that says what a project waits for.</summary>
    public const string Requirements = "requirements";

    /// <summary>The projects in <see cref="Requirements"/>, spelled as the game does.</summary>
    public const string Projects = "projecRequirements";

    private const string ByItems = "CONTRIBUTE_AMOUNT_OF_ITEMS";
    private const string Id = "id";
    private const string Title = "title";
    private const string Phases = "phases";
    private const string StepList = "steps";
    private const string Goals = "goals";

    private readonly Func<long> _newId = OfferEdit.NewIds(library);

    /// <summary>The steps of every phase, in the order they are done.</summary>
    /// <param name="project">The project.</param>
    /// <returns>The steps.</returns>
    public static IReadOnlyList<JsonObject> Steps(JsonObject project) => [.. JsonEdit.Objects(project, Phases).SelectMany(phase => JsonEdit.Objects(phase, StepList))];

    /// <summary>Whether a goal takes items; the others ask for quests.</summary>
    /// <param name="goal">The goal.</param>
    /// <returns>True if so.</returns>
    public static bool TakesItems(JsonObject goal) => JsonEdit.Text(goal, "goalType") == ByItems;

    /// <summary>Adds a goal that takes one of an item.</summary>
    /// <param name="step">The step.</param>
    /// <param name="item">The item's id.</param>
    public void AddGoal(JsonObject step, long item) => JsonEdit.List(step, Goals)?.Add(NewGoal(item));

    /// <summary>Adds a step after the last one that takes one of an item.</summary>
    /// <param name="project">The project.</param>
    /// <param name="item">The item's id.</param>
    /// <param name="title">Its English title.</param>
    public void AddStep(JsonObject project, long item, string title)
    {
        if (JsonEdit.List(JsonEdit.Objects(project, Phases).LastOrDefault(), StepList) is not { } steps)
        {
            return;
        }

        long id = _newId();
        steps.Add(new JsonObject { [Id] = JsonEdit.New(id), [Goals] = new JsonArray(NewGoal(item)), ["rewardPackage"] = NoRewards() });
        TextEdit.Set(Texts, TextEdit.English, [Key(project), StepList, Key(id), Title], title);
    }

    /// <summary>Takes a step out, with its words.</summary>
    /// <param name="project">The project.</param>
    /// <param name="step">The step.</param>
    public void RemoveStep(JsonObject project, JsonObject step)
    {
        ArgumentNullException.ThrowIfNull(step);
        ((JsonArray)step.Parent!).Remove(step);
        foreach (JsonObject language in Languages())
        {
            JsonEdit.Group(JsonEdit.Group(language, Key(project)), StepList)?.Remove(Key(step));
        }
    }

    /// <summary>
    /// Goes back to the shipped version of a project. Steps the operator added go with their words, and removed ones come back with
    /// theirs; other changed words stay. Does nothing for a project the operator added.
    /// </summary>
    /// <param name="project">The project.</param>
    public void Restore(JsonObject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        if (library.Require(FileName).ShippedOf(project)?.DeepClone() is not JsonObject shipped)
        {
            return;
        }

        string[] before = [.. Steps(project).Select(Key)];
        string[] after = [.. Steps(shipped).Select(Key)];
        JsonArray projects = (JsonArray)project.Parent!;
        projects[projects.IndexOf(project)] = shipped;
        foreach ((string code, JsonNode? language) in Texts.ToArray())
        {
            JsonObject? steps = JsonEdit.Group(JsonEdit.Group(language, Key(shipped)), StepList);
            foreach (string added in before.Except(after))
            {
                steps?.Remove(added);
            }

            JsonObject? old = JsonEdit.Group(JsonEdit.Group(JsonEdit.Group(library.Require(TextsFileName).Shipped, code), Key(shipped)), StepList);
            foreach (string removed in after.Except(before))
            {
                foreach (string name in JsonEdit.Group(old, removed)?.Select(text => text.Key) ?? [])
                {
                    TextEdit.Set(Texts, code, [Key(shipped), StepList, removed, name], JsonEdit.Text(JsonEdit.Group(old, removed), name));
                }
            }
        }
    }

    /// <summary>
    /// Adds a copy of a project that waits for no other. The game shows it with the pictures of the first one. Steps and goals that ask
    /// for quests stay behind: a quest counts for one goal alone.
    /// </summary>
    /// <param name="project">The project.</param>
    /// <returns>The copy's id, or null when no step takes items.</returns>
    public long? Copy(JsonObject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        JsonObject copy = (JsonObject)project.DeepClone();
        copy.Remove(Requirements);
        Dictionary<string, string> steps = new(StringComparer.Ordinal);
        foreach (JsonObject phase in JsonEdit.Objects(copy, Phases).ToArray())
        {
            JsonEdit.Set(phase, Id, _newId());
            foreach (JsonObject step in JsonEdit.Objects(phase, StepList).ToArray())
            {
                JsonArray goals = JsonEdit.List(step, Goals) ?? [];
                foreach (JsonObject goal in goals.OfType<JsonObject>().ToArray())
                {
                    if (TakesItems(goal))
                    {
                        JsonEdit.Set(goal, Id, _newId());
                    }
                    else
                    {
                        goals.Remove(goal);
                    }
                }

                if (goals.Count == 0)
                {
                    JsonEdit.List(phase, StepList)!.Remove(step);
                    continue;
                }

                long id = _newId();
                steps[Key(step)] = Key(id);
                JsonEdit.Set(step, Id, id);
            }
        }

        if (steps.Count == 0)
        {
            return null;
        }

        long made = _newId();
        JsonEdit.Set(copy, Id, made);
        ((JsonArray)project.Parent!).Add(copy);
        foreach (JsonObject language in Languages())
        {
            if (JsonEdit.Group(language, Key(project))?.DeepClone() is not JsonObject words)
            {
                continue;
            }

            if (JsonEdit.Group(words, StepList) is { } old)
            {
                words[StepList] = new JsonObject(old.Where(step => steps.ContainsKey(step.Key)).Select(step => KeyValuePair.Create(steps[step.Key], step.Value?.DeepClone())));
            }

            if (JsonEdit.Text(words, Title) is { } title)
            {
                JsonEdit.Set(words, Title, $"{title} (2)");
            }

            language[Key(made)] = words;
        }

        return made;
    }

    /// <summary>The projects a project can wait for: the others that do not wait for it themselves.</summary>
    /// <param name="project">The project.</param>
    /// <returns>The projects.</returns>
    public static IReadOnlyList<JsonObject> CanFollow(JsonObject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        List<JsonObject> free = [.. (project.Parent as JsonArray ?? []).OfType<JsonObject>()];
        HashSet<long> waiting = [JsonEdit.Id(project, Id)];
        while (free.FirstOrDefault(other => waiting.Contains(JsonEdit.Id(other, Id)) || Needed(other).Any(waiting.Contains)) is { } later)
        {
            waiting.Add(JsonEdit.Id(later, Id));
            free.Remove(later);
        }

        return free;
    }

    /// <summary>Takes a project out, with its words. A project that waited for it waits no more.</summary>
    /// <param name="project">The project.</param>
    public void Remove(JsonObject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        JsonArray projects = (JsonArray)project.Parent!;
        projects.Remove(project);
        foreach (JsonArray needed in projects.Select(other => JsonEdit.List(JsonEdit.Group(other, Requirements), Projects)).OfType<JsonArray>())
        {
            foreach (JsonObject before in needed.OfType<JsonObject>().Where(before => JsonEdit.Id(before, "gameAssetId") == JsonEdit.Id(project, Id)).ToArray())
            {
                needed.Remove(before);
            }
        }

        foreach (JsonObject language in Languages())
        {
            language.Remove(Key(project));
        }
    }

    private static IEnumerable<long> Needed(JsonObject project) => JsonEdit.Objects(JsonEdit.Group(project, Requirements), Projects).Select(needed => JsonEdit.Id(needed, "gameAssetId"));

    /// <summary>How the words name a project or step.</summary>
    /// <param name="node">The project or step.</param>
    /// <returns>Its id.</returns>
    public static string Key(JsonObject node) => Key(JsonEdit.Id(node, Id));

    private static string Key(long id) => id.ToString(CultureInfo.InvariantCulture);

    private JsonObject Texts => (JsonObject)library.Require(TextsFileName).Root;

    private IEnumerable<JsonObject> Languages() => Texts.Select(language => language.Value).OfType<JsonObject>();

    private static JsonObject NoRewards() => new() { ["rewardedItems"] = new JsonArray() };

    private JsonObject NewGoal(long item) => new()
    {
        [Id] = JsonEdit.New(_newId()),
        ["goalType"] = ByItems,
        ["amount"] = JsonEdit.New(1),
        ["targetIds"] = new JsonArray(JsonEdit.New(item)),
        ["maxRewards"] = JsonEdit.New(1),
        ["rewardPackage"] = NoRewards(),
    };
}
