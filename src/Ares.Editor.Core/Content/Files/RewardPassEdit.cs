using System.Text.Json.Nodes;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// The levels of a Reward Pass (<c>reward-passes.json</c>). A level is an entry everybody gets for its points, and maybe one for those
/// who bought the pass, which costs nothing. Levels count from 1 without a gap, on pages of at most six.
/// </summary>
public static class RewardPassEdit
{
    /// <summary>The content file.</summary>
    public const string FileName = "reward-passes.json";

    private const string Level = "level";
    private const string Cost = "cost";
    private const string Rewards = "rewards";
    private const string Shown = "shown";
    private const string Premium = "premium";
    private const string Pages = "pages";
    private const string PageEntries = "entries";
    private const int LevelsOfPage = 6;

    /// <summary>The entries of every page, by level.</summary>
    /// <param name="pass">The pass.</param>
    /// <returns>The entries.</returns>
    public static IReadOnlyList<JsonObject> Entries(JsonObject pass) => [.. JsonEdit.Objects(pass, Pages).SelectMany(page => JsonEdit.Objects(page, PageEntries)).OrderBy(LevelOf)];

    /// <summary>The level of an entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The level.</returns>
    public static int LevelOf(JsonObject entry) => (int)(JsonEdit.Number(entry, Level) ?? 0);

    /// <summary>Whether an entry is only for those who bought the pass.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>True if so.</returns>
    public static bool IsPremium(JsonObject entry) => JsonEdit.Flag(entry, Premium);

    /// <summary>Adds a level after the last one, for the points of the last one.</summary>
    /// <param name="library">The content files, which no new id may be in.</param>
    /// <param name="book">The names, which know what belongs to a thing.</param>
    /// <param name="pass">The pass.</param>
    /// <param name="thing">What the level gives.</param>
    public static void AddLevel(ContentLibrary library, NameBook book, JsonObject pass, long thing)
    {
        ArgumentNullException.ThrowIfNull(pass);
        IReadOnlyList<JsonObject> entries = Entries(pass);
        int last = entries.Count > 0 ? LevelOf(entries[^1]) : 0;
        double cost = JsonEdit.Number(entries.LastOrDefault(entry => !IsPremium(entry)), Cost) ?? 0;
        JsonObject? page = JsonEdit.Objects(pass, Pages).LastOrDefault();
        if (page is null || JsonEdit.Objects(page, PageEntries).Select(LevelOf).Distinct().Count() >= LevelsOfPage)
        {
            page = new JsonObject { ["pageId"] = JsonEdit.New(OfferEdit.NewId(library)), [PageEntries] = new JsonArray() };
            if (JsonEdit.List(pass, Pages) is { } pages)
            {
                pages.Add(page);
            }
            else
            {
                pass[Pages] = new JsonArray(page);
            }
        }

        JsonEdit.List(page, PageEntries)!.Add(New(library, book, last + 1, cost, thing));
    }

    /// <summary>Gives those who bought the pass something at a level that has nothing for them yet.</summary>
    /// <param name="library">The content files, which the new id may not be in.</param>
    /// <param name="book">The names, which know what belongs to a thing.</param>
    /// <param name="beside">The level's entry for everybody.</param>
    /// <param name="thing">What it gives.</param>
    public static void AddPremium(ContentLibrary library, NameBook book, JsonObject beside, long thing)
    {
        ArgumentNullException.ThrowIfNull(beside);
        JsonObject entry = New(library, book, LevelOf(beside), 0, thing);
        JsonEdit.Set(entry, Premium, true);
        ((JsonArray)beside.Parent!).Add(entry);
    }

    /// <summary>Takes a level out. Those after it move up by one.</summary>
    /// <param name="pass">The pass.</param>
    /// <param name="level">The level.</param>
    public static void RemoveLevel(JsonObject pass, int level)
    {
        foreach (JsonObject entry in Entries(pass))
        {
            if (LevelOf(entry) == level)
            {
                ((JsonArray)entry.Parent!).Remove(entry);
            }
            else if (LevelOf(entry) > level)
            {
                JsonEdit.Set(entry, Level, LevelOf(entry) - 1);
            }
        }

        foreach (JsonObject page in JsonEdit.Objects(pass, Pages).Where(page => !JsonEdit.Objects(page, PageEntries).Any()).ToArray())
        {
            JsonEdit.List(pass, Pages)!.Remove(page);
        }
    }

    /// <summary>Lets every level take the same points.</summary>
    /// <param name="pass">The pass.</param>
    /// <param name="points">The points.</param>
    public static void SetPoints(JsonObject pass, double points)
    {
        foreach (JsonObject entry in Entries(pass).Where(entry => !IsPremium(entry)))
        {
            JsonEdit.Set(entry, Cost, points);
        }
    }

    /// <summary>Call after changing what an entry gives: the menu shows that again, and not what it showed in its place.</summary>
    /// <param name="entry">The entry.</param>
    public static void ShowWhatItGives(JsonObject entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        entry.Remove(Shown);
    }

    private static JsonObject New(ContentLibrary library, NameBook book, int level, double cost, long thing) => new()
    {
        ["entryId"] = JsonEdit.New(OfferEdit.NewId(library)),
        [Level] = JsonEdit.New(level),
        [Cost] = JsonEdit.New(cost),
        [Rewards] = new JsonArray([.. RewardEdit.Of(book, thing)]),
    };
}
