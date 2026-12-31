using System.Text.Json.Nodes;
using Ares.Editor.Core.Content.Files;
using Ares.Editor.Core.Fields;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Tests;

/// <summary>The live events: what their tab changes, and that saving writes only that.</summary>
public sealed class LiveEventEditTests : IDisposable
{
    private static readonly DateTimeOffset s_now = DateTimeOffset.FromUnixTimeSeconds(1_000_000);

    private readonly TemporaryFolder _folder = new();

    public LiveEventEditTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder.Path, "gamedata"));
        _folder.Write("content/events.json", """{ "events": [{ "name": "Flames", "state": "dates", "rewardPasses": [7], "projects": [8] }] }""");
        _folder.Write("content/reward-passes.json", """{ "passes": [{ "battlePassId": 7, "name": "Winter", "freeItem": 9, "pages": [] }] }""");
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Switching_an_event_on_is_what_the_guide_shows()
    {
        ContentFile file = Library().Require(LiveEventEdit.FileName);
        JsonEdit.Set(Flames(file), LiveEventEdit.Switch, "on");
        file.Touch();

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{ "events": [{ "name": "Flames", "state": "on" }] }"""), JsonNode.Parse(file.ToChangesText()!)));
        Saves(file);
    }

    [Fact]
    public void No_two_events_have_the_same_name()
    {
        ContentFile file = Library().Require(LiveEventEdit.FileName);
        JsonObject made = LiveEventEdit.Add(file.Root);
        Assert.Equal("New event 2", LiveEventEdit.NameOf(LiveEventEdit.Add(file.Root)));

        Assert.False(LiveEventEdit.Rename(made, "FLAMES"));
        Assert.False(LiveEventEdit.Rename(made, " "));
        Assert.True(LiveEventEdit.Rename(made, " Snow "));
        Assert.True(LiveEventEdit.Rename(Flames(file), "flames"));

        Assert.Equal(["flames", "Snow", "New event 2"], LiveEventEdit.Events(file.Root).Select(LiveEventEdit.NameOf));
        file.Touch();
        file.Save();
        Assert.Equal(["Snow", "New event 2", "flames"], LiveEventEdit.Events(Library().Require(LiveEventEdit.FileName).Root).Select(LiveEventEdit.NameOf).OrderByDescending(name => name == "Snow").ThenByDescending(name => name == "New event 2"));
    }

    [Fact]
    public void An_event_decides_over_the_dates_of_what_it_has()
    {
        ContentFile file = Library().Require(LiveEventEdit.FileName);
        JsonObject flames = Flames(file);
        Assert.Equal(["Ended 1 Jan 1970", "Ended 1 Jan 1970", "By the dates of what it has"], [Pass(7), Pass(99), LiveEventEdit.State(flames, s_now)]);

        JsonEdit.Set(flames, LiveEventEdit.EndAt, UnixTime.NoEnd);
        Assert.Equal(["Open", "Ended 1 Jan 1970", "Open"], [Pass(7), Pass(99), LiveEventEdit.State(flames, s_now)]);
        JsonEdit.Set(flames, LiveEventEdit.Switch, "off");
        Assert.Equal(["Closed with its event", "Off"], [Pass(7), LiveEventEdit.State(flames, s_now)]);
        Assert.Equal("Open", LiveEventEdit.State(null, LiveEventEdit.Passes, 7, 1, UnixTime.NoEnd, s_now));
        return;

        string Pass(long id) => LiveEventEdit.State(file.Root, LiveEventEdit.Passes, id, 1, 2, s_now);
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData(5L, 6L, true)]
    [InlineData(6L, 6L, false)]
    [InlineData(150L, null, true)]
    [InlineData(200L, null, false)]
    [InlineData(null, 100L, false)]
    public void An_event_with_one_date_takes_the_other_from_each_of_its_own(long? start, long? end, bool fine)
    {
        JsonObject flames = Flames(Library().Require(LiveEventEdit.FileName));
        foreach ((string name, long? date) in ((string, long?)[])[(LiveEventEdit.StartAt, start), (LiveEventEdit.EndAt, end)])
        {
            if (date is { } seconds)
            {
                JsonEdit.Set(flames, name, seconds);
            }
        }

        // The project is gone, which is no fault of the event.
        Assert.Equal(fine, LiveEventEdit.EndsAfterItStarts(flames, (list, _) => list == LiveEventEdit.Passes ? (100, 200) : null));
    }

    [Fact]
    public void A_pass_goes_by_its_name()
    {
        ContentNames names = new(NameBook.Load(Path.Combine(_folder.Path, "gamedata")), Library());

        Assert.Equal([("Winter", ThingKind.Pass), ("Winter Reward Pass", ThingKind.Unlock)], ((long[])[7, 9]).Select(names.Of).Select(thing => (thing.Name, thing.Kind)));
    }

    private static JsonObject Flames(ContentFile file) => LiveEventEdit.Events(file.Root).First();

    // What is saved leads to the same file again when it is read, as the server reads it.
    private void Saves(ContentFile file)
    {
        file.Touch();
        file.Save();
        Assert.False(file.IsDirty);
        Assert.True(JsonNode.DeepEquals(file.Root, Library().Require(file.Name).Root));
    }

    private ContentLibrary Library() => ContentLibrary.Load(Path.Combine(_folder.Path, "content"), Path.Combine(_folder.Path, "my-changes"));
}
