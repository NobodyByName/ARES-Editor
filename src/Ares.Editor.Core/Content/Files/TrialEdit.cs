using System.Globalization;
using System.Text.Json.Nodes;

namespace Ares.Editor.Core.Content.Files;

/// <summary>
/// The Trials, their weeks, seasons and ranks (<c>trials.json</c>) with their words (<c>trial-texts.json</c>). The server wants a Trial in
/// every week, a rank for every index from 0 in every season, an English text for each of them, and none for those it does not have.
/// </summary>
/// <param name="library">The content files; both must be there.</param>
public sealed class TrialEdit(ContentLibrary library)
{
    /// <summary>The file with the Trials, weeks and ranks.</summary>
    public const string FileName = "trials.json";

    /// <summary>The file with their words.</summary>
    public const string TextsFileName = "trial-texts.json";

    /// <summary>The list of the Trials, in the file and in each language.</summary>
    public const string Trials = "trials";

    /// <summary>The list of the ranks, in the file and in each language.</summary>
    public const string Ranks = "ranks";

    /// <summary>What stars draw from, by name.</summary>
    public const string Rewards = "rewards";

    /// <summary>The start of a week or season.</summary>
    public const string StartAt = "startAt";

    /// <summary>The end of a week or season.</summary>
    public const string EndAt = "endAt";

    private const string Id = "id";
    private const string SeasonList = "seasons";
    private const string Windows = "windows";
    private const string WindowId = "windowId";
    private const string SeasonId = "seasonId";
    private const string Index = "index";
    private const string Stars = "stars";
    private const string Points = "points";
    private const string Shares = "shares";
    private const string Share = "share";
    private const long WeekSeconds = 7 * 86400;
    private const double Tolerance = 0.001;

    private readonly Func<long> _newId = OfferEdit.NewIds(library);

    /// <summary>The seasons.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The seasons, the first one first.</returns>
    public static IReadOnlyList<JsonObject> Seasons(JsonNode? file) => [.. JsonEdit.Objects(file, SeasonList)];

    /// <summary>The weeks of a season.</summary>
    /// <param name="season">The season.</param>
    /// <returns>The weeks, the first one first.</returns>
    public static IReadOnlyList<JsonObject> Weeks(JsonObject season) => [.. JsonEdit.Objects(season, Windows)];

    /// <summary>The Trials of every week.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The Trials by the id of their week.</returns>
    public static ILookup<long, JsonObject> ByWeek(JsonNode? file) => JsonEdit.Objects(file, Trials).ToLookup(trial => JsonEdit.Id(trial, WindowId));

    /// <summary>The ranks of a season.</summary>
    /// <param name="file">The file.</param>
    /// <param name="season">The season.</param>
    /// <returns>The ranks, the lowest first.</returns>
    public static IReadOnlyList<JsonObject> RanksOf(JsonNode? file, JsonObject season) =>
        [.. JsonEdit.Objects(file, Ranks).Where(rank => JsonEdit.Id(rank, SeasonId) == JsonEdit.Id(season, Id)).OrderBy(rank => JsonEdit.Number(rank, Index))];

    /// <summary>The week that began last. After the last season the first comes again, a whole number of weeks later.</summary>
    /// <param name="file">The file.</param>
    /// <param name="now">The time.</param>
    /// <returns>The week, and by how many seconds its dates are later than those of the file; null before the first one.</returns>
    public static (JsonObject Week, long Later)? Current(JsonNode? file, DateTimeOffset now)
    {
        IReadOnlyList<JsonObject> seasons = Seasons(file);
        if (seasons.Count == 0)
        {
            return null;
        }

        long first = Seconds(seasons[0], StartAt);
        long length = Math.Max(1, WholeWeeks(Seconds(seasons[^1], EndAt) - first)) * WeekSeconds;
        long time = now.ToUnixTimeSeconds();
        long later = Math.Max(0, time - first) / length * length;
        return seasons.SelectMany(Weeks).LastOrDefault(week => Seconds(week, StartAt) + later <= time) is { } current ? (current, later) : null;
    }

    /// <summary>What the server refuses about a season and its weeks.</summary>
    /// <param name="file">The file.</param>
    /// <param name="season">The season.</param>
    /// <returns>A few words for it, or null when all is well.</returns>
    public static string? Problem(JsonNode? file, JsonObject season)
    {
        IReadOnlyList<JsonObject> seasons = Seasons(file);
        int index = seasons.TakeWhile(other => other != season).Count();
        IReadOnlyList<JsonObject> weeks = Weeks(season);
        return Seconds(season, EndAt) <= Seconds(season, StartAt) ? "The season has to end after it starts"
            : index > 0 && Seconds(season, StartAt) < Seconds(seasons[index - 1], EndAt) ? "The season has to start after the one before it ends"
            : index < seasons.Count - 1 && Seconds(seasons[index + 1], StartAt) < Seconds(season, EndAt) ? "The season has to end before the next one starts"
            : weeks.Any(week => Seconds(week, EndAt) <= Seconds(week, StartAt)) ? "A week has to end after it starts"
            : weeks.Any(week => Seconds(week, StartAt) < Seconds(season, StartAt) || Seconds(week, EndAt) > Seconds(season, EndAt)) ? "The weeks have to be within their season"
            : weeks.Zip(weeks.Skip(1)).Any(pair => Seconds(pair.Second, StartAt) < Seconds(pair.First, EndAt)) ? "A week has to start after the one before it ends"
            : weeks.Any(week => !ByWeek(file)[JsonEdit.Id(week, Id)].Any()) ? "Every week needs a Trial"
            : null;
    }

    /// <summary>The Trials of weeks that are gone, which the server refuses.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The Trials.</returns>
    public static IReadOnlyList<JsonObject> WithoutWeek(JsonNode? file)
    {
        HashSet<long> weeks = [.. Seasons(file).SelectMany(Weeks).Select(week => JsonEdit.Id(week, Id))];
        return [.. JsonEdit.Objects(file, Trials).Where(trial => !weeks.Contains(JsonEdit.Id(trial, WindowId)))];
    }

    /// <summary>Whether the stars of a Trial are what the server takes: each for more points than the one before.</summary>
    /// <param name="trial">The Trial.</param>
    /// <returns>True if so.</returns>
    public static bool StarsRise(JsonObject trial)
    {
        double[] points = [.. JsonEdit.Objects(trial, Stars).Select(star => JsonEdit.Number(star, Points) ?? 0)];
        return points.Length > 0 && points[0] >= 1 && points.Zip(points.Skip(1)).All(pair => pair.Second > pair.First);
    }

    /// <summary>The shares of a rank's table together; the server wants 1.</summary>
    /// <param name="rank">The rank.</param>
    /// <returns>The sum, exactly 1 when the server takes it for that.</returns>
    public static double SharesOf(JsonObject rank)
    {
        double sum = JsonEdit.Objects(rank, Shares).Sum(share => JsonEdit.Number(share, Share) ?? 0);
        return Math.Abs(sum - 1) <= Tolerance ? 1 : sum;
    }

    /// <summary>Lets two Trials change places: each keeps what it is and goes into the week of the other.</summary>
    /// <param name="trial">A Trial.</param>
    /// <param name="other">The other one.</param>
    public static void Exchange(JsonObject trial, JsonObject other)
    {
        long week = JsonEdit.Id(trial, WindowId);
        JsonEdit.Set(trial, WindowId, JsonEdit.Id(other, WindowId));
        JsonEdit.Set(other, WindowId, week);
    }

    /// <summary>Puts a copy of a Trial into a week, with its words.</summary>
    /// <param name="trial">The Trial.</param>
    /// <param name="week">The week.</param>
    /// <returns>The copy.</returns>
    public JsonObject Copy(JsonObject trial, JsonObject week)
    {
        JsonObject copy = CopyOf(trial, Trials);
        JsonEdit.Set(copy, WindowId, JsonEdit.Id(week, Id));
        return copy;
    }

    /// <summary>Takes a Trial or a rank out, with its words. The ranks above a rank move down.</summary>
    /// <param name="entry">The Trial or rank.</param>
    public void Remove(JsonObject entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        JsonArray list = (JsonArray)entry.Parent!;
        string words = list == JsonEdit.List(File, Ranks) ? Ranks : Trials;
        list.Remove(entry);
        foreach (JsonObject language in Languages())
        {
            JsonEdit.Group(language, words)?.Remove(Key(entry));
        }

        if (words == Ranks)
        {
            Shift(entry, -1);
        }
    }

    /// <summary>Adds a copy of a rank above it. The ranks above move up.</summary>
    /// <param name="rank">The rank.</param>
    public void AddRank(JsonObject rank)
    {
        Shift(rank, 1);
        JsonEdit.Set(CopyOf(rank, Ranks), Index, (JsonEdit.Number(rank, Index) ?? 0) + 1);
    }

    /// <summary>Adds a week at the end of the last season, which ends that much later, with a copy of the Trials of the week before.</summary>
    /// <returns>The week.</returns>
    public JsonObject AddWeek()
    {
        JsonObject season = Seasons(File)[^1];
        JsonObject last = Weeks(season)[^1];
        JsonObject[] trials = [.. ByWeek(File)[JsonEdit.Id(last, Id)]];
        long length = Math.Max(1, WholeWeeks(Seconds(last, EndAt) - Seconds(last, StartAt))) * WeekSeconds;
        JsonObject week = Later(last, length);
        JsonEdit.List(season, Windows)!.Add(week);
        JsonEdit.Set(season, EndAt, Seconds(season, EndAt) + length);
        foreach (JsonObject trial in trials)
        {
            Copy(trial, week);
        }

        return week;
    }

    /// <summary>Adds a season after the last one that is a copy of it: its weeks with their Trials, and its ranks.</summary>
    /// <returns>The season.</returns>
    public JsonObject AddSeason()
    {
        JsonObject last = Seasons(File)[^1];
        ILookup<long, JsonObject> trials = ByWeek(File);
        IReadOnlyList<JsonObject> ranks = RanksOf(File, last);
        long later = WholeWeeks(Seconds(last, EndAt) - Seconds(last, StartAt)) * WeekSeconds;
        JsonObject season = Later(last, later);
        JsonArray weeks = [];
        season[Windows] = weeks;
        JsonEdit.List(File, SeasonList)!.Add(season);
        foreach (JsonObject before in Weeks(last))
        {
            JsonObject week = Later(before, later);
            weeks.Add(week);
            foreach (JsonObject trial in trials[JsonEdit.Id(before, Id)].ToArray())
            {
                Copy(trial, week);
            }
        }

        foreach (JsonObject rank in ranks)
        {
            JsonEdit.Set(CopyOf(rank, Ranks), SeasonId, JsonEdit.Id(season, Id));
        }

        return season;
    }

    /// <summary>Takes a week out, with its Trials.</summary>
    /// <param name="week">The week.</param>
    public void RemoveWeek(JsonObject week)
    {
        ArgumentNullException.ThrowIfNull(week);
        ((JsonArray)week.Parent!).Remove(week);
        foreach (JsonObject trial in ByWeek(File)[JsonEdit.Id(week, Id)].ToArray())
        {
            Remove(trial);
        }
    }

    /// <summary>Takes a season out, with its weeks, Trials and ranks.</summary>
    /// <param name="season">The season.</param>
    public void RemoveSeason(JsonObject season)
    {
        ArgumentNullException.ThrowIfNull(season);
        foreach (JsonObject week in Weeks(season))
        {
            RemoveWeek(week);
        }

        foreach (JsonObject rank in RanksOf(File, season).Reverse())
        {
            Remove(rank);
        }

        ((JsonArray)season.Parent!).Remove(season);
    }

    /// <summary>The Trials that draw a star's reward from a list.</summary>
    /// <param name="file">The file.</param>
    /// <param name="reward">The list's name.</param>
    /// <returns>How many.</returns>
    public static int UsesOf(JsonNode? file, string reward) => JsonEdit.Objects(file, Trials).Count(trial => JsonEdit.Objects(trial, Stars).Any(star => JsonEdit.Text(star, "reward") == reward));

    /// <summary>How the words name a Trial or rank.</summary>
    /// <param name="node">The Trial or rank.</param>
    /// <returns>Its id.</returns>
    public static string Key(JsonObject node) => JsonEdit.Id(node, Id).ToString(CultureInfo.InvariantCulture);

    private JsonObject File => (JsonObject)library.Require(FileName).Root;

    private static long Seconds(JsonNode? node, string name) => (long)(JsonEdit.Number(node, name) ?? 0);

    private static long WholeWeeks(long seconds) => (seconds + WeekSeconds - 1) / WeekSeconds;

    private IEnumerable<JsonObject> Languages() => ((JsonObject)library.Require(TextsFileName).Root).Select(language => language.Value).OfType<JsonObject>();

    // A copy of a week or season so many seconds later.
    private JsonObject Later(JsonObject dated, long seconds)
    {
        JsonObject copy = (JsonObject)dated.DeepClone();
        JsonEdit.Set(copy, Id, _newId());
        JsonEdit.Set(copy, StartAt, Seconds(dated, StartAt) + seconds);
        JsonEdit.Set(copy, EndAt, Seconds(dated, EndAt) + seconds);
        return copy;
    }

    // A copy of a Trial or rank at the end of its list, with its words.
    private JsonObject CopyOf(JsonObject entry, string words)
    {
        JsonObject copy = (JsonObject)entry.DeepClone();
        JsonEdit.Set(copy, Id, _newId());
        ((JsonArray)entry.Parent!).Add(copy);
        foreach (JsonObject texts in Languages().Select(language => JsonEdit.Group(language, words)).OfType<JsonObject>())
        {
            if (texts[Key(entry)] is { } text)
            {
                texts[Key(copy)] = text.DeepClone();
            }
        }

        return copy;
    }

    // Moves the ranks above one.
    private void Shift(JsonObject rank, int by)
    {
        double index = JsonEdit.Number(rank, Index) ?? 0;
        foreach (JsonObject above in JsonEdit.Objects(File, Ranks).Where(other => JsonEdit.Id(other, SeasonId) == JsonEdit.Id(rank, SeasonId) && JsonEdit.Number(other, Index) > index).ToArray())
        {
            JsonEdit.Set(above, Index, (JsonEdit.Number(above, Index) ?? 0) + by);
        }
    }
}
