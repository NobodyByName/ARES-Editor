using System.Text.Json.Nodes;
using Ares.Editor.Core.Fields;

namespace Ares.Editor.Core.Content.Files;

/// <summary>The live events (<c>events.json</c>): when each is on, and the Reward Passes and projects that are open with it.</summary>
public static class LiveEventEdit
{
    /// <summary>The content file.</summary>
    public const string FileName = "events.json";

    /// <summary>The Reward Passes of an event, by id. Each belongs to one event at most.</summary>
    public const string Passes = "rewardPasses";

    /// <summary>The projects of an event, by id. Each belongs to one event at most.</summary>
    public const string Projects = "projects";

    /// <summary>Its start; without one, that of each pass and project.</summary>
    public const string StartAt = "startAt";

    /// <summary>Its end; without one, that of each pass and project.</summary>
    public const string EndAt = "endAt";

    /// <summary>Whether it is on, off or follows its dates.</summary>
    public const string Switch = "state";

    private const string List = "events";
    private const string Name = "name";
    private const string On = "on";
    private const string Off = "off";
    private const string ByDates = "dates";

    /// <summary>The states an event can be in.</summary>
    public static IReadOnlyList<FieldOption> States { get; } = [new(ByDates, "By its dates", "📅"), new(On, "On", "✅"), new(Off, "Off", "⏸️")];

    /// <summary>The events.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The events.</returns>
    public static IEnumerable<JsonObject> Events(JsonNode? file) => JsonEdit.Objects(file, List);

    /// <summary>The name of an event, which tells it apart.</summary>
    /// <param name="live">The event.</param>
    /// <returns>The name.</returns>
    public static string NameOf(JsonObject live) => JsonEdit.Text(live, Name) ?? string.Empty;

    /// <summary>Adds an event that is on by its dates and that nothing belongs to yet.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The event.</returns>
    public static JsonObject Add(JsonNode file)
    {
        JsonArray events = JsonEdit.List(file, List)!;
        JsonObject live = new() { [Name] = JsonEdit.FreeName(events, Name, "New event"), [Switch] = ByDates, [Passes] = new JsonArray(), [Projects] = new JsonArray() };
        events.Add(live);
        return live;
    }

    /// <summary>Names an event, unless another one has the name: the server does not tell capitals apart.</summary>
    /// <param name="live">The event.</param>
    /// <param name="name">The name.</param>
    /// <returns>Whether it has the name now.</returns>
    public static bool Rename(JsonObject live, string? name)
    {
        ArgumentNullException.ThrowIfNull(live);
        if (string.IsNullOrWhiteSpace(name) || ((JsonArray)live.Parent!).OfType<JsonObject>().Any(other => other != live && string.Equals(NameOf(other), name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        JsonEdit.Set(live, Name, name.Trim());
        return true;
    }

    /// <summary>The event a Reward Pass or project belongs to.</summary>
    /// <param name="file">The file, or null when the server has none.</param>
    /// <param name="list"><see cref="Passes"/> or <see cref="Projects"/>.</param>
    /// <param name="id">The id.</param>
    /// <returns>The event, or null.</returns>
    public static JsonObject? Of(JsonNode? file, string list, long id) => Events(file).FirstOrDefault(live => Ids(live, list).Contains(id));

    /// <summary>The Reward Passes or projects of an event.</summary>
    /// <param name="live">The event.</param>
    /// <param name="list"><see cref="Passes"/> or <see cref="Projects"/>.</param>
    /// <returns>Their ids.</returns>
    public static IEnumerable<long> Ids(JsonObject live, string list) => (JsonEdit.List(live, list) ?? []).Select(id => (long)(JsonEdit.Number(id) ?? 0));

    /// <summary>Whether a Reward Pass or project is open.</summary>
    /// <param name="file">The file with the events, or null when the server has none.</param>
    /// <param name="list"><see cref="Passes"/> or <see cref="Projects"/>.</param>
    /// <param name="id">The id.</param>
    /// <param name="start">Its own start.</param>
    /// <param name="end">Its own end.</param>
    /// <param name="now">The time to look at.</param>
    /// <returns>A few words for it.</returns>
    public static string State(JsonNode? file, string list, long id, double? start, double? end, DateTimeOffset now)
    {
        JsonObject? live = Of(file, list, id);
        return JsonEdit.Text(live, Switch) switch
        {
            On => "Open with its event",
            Off => "Closed with its event",
            _ => UnixTime.State(JsonEdit.Number(live, StartAt) ?? start, JsonEdit.Number(live, EndAt) ?? end, now),
        };
    }

    /// <summary>Whether an event is on.</summary>
    /// <param name="live">The event.</param>
    /// <param name="now">The time to look at.</param>
    /// <returns>A few words for it.</returns>
    public static string State(JsonObject live, DateTimeOffset now) => JsonEdit.Text(live, Switch) switch
    {
        On => "On",
        Off => "Off",
        _ when !live.ContainsKey(StartAt) && !live.ContainsKey(EndAt) => "By the dates of what it has",
        _ => UnixTime.State(JsonEdit.Number(live, StartAt), JsonEdit.Number(live, EndAt), now),
    };

    /// <summary>
    /// Whether the dates of an event are what the server takes: it ends after it starts, and so does each of its passes and projects where
    /// the event has only one of the dates.
    /// </summary>
    /// <param name="live">The event.</param>
    /// <param name="own">The dates of a pass (<see cref="Passes"/>) or project (<see cref="Projects"/>) in its own file, or null for one that is gone.</param>
    /// <returns>True if so.</returns>
    public static bool EndsAfterItStarts(JsonObject live, Func<string, long, (double Start, double End)?> own)
    {
        ArgumentNullException.ThrowIfNull(own);
        double? start = JsonEdit.Number(live, StartAt);
        double? end = JsonEdit.Number(live, EndAt);
        return !(start >= end) && ((string[])[Passes, Projects]).SelectMany(list => Ids(live, list).Select(id => own(list, id))).All(dates => dates is not { } known || (start ?? known.Start) < (end ?? known.End));
    }
}
