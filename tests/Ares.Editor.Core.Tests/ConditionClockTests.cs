using System.Globalization;
using Ares.Editor.Core.Content;

namespace Ares.Editor.Core.Tests;

/// <summary>The timetable of map conditions, as the server works it out.</summary>
public sealed class ConditionClockTests
{
    private static readonly ConditionClock s_clock = new(60, 1, 2);

    [Theory]
    [InlineData("2026-12-24T14:59:00Z", 13)]
    [InlineData("2026-12-24T15:00:00Z", 14)]
    [InlineData("2026-12-24T15:59:59Z", 14)]
    public void An_entry_runs_for_its_turn(string time, int entry) => Assert.Equal(entry, s_clock.EntryAt(Time(time), 24));

    [Fact]
    public void A_list_starts_later_each_day()
    {
        int today = s_clock.EntryAt(Time("2026-12-24T14:59:00Z"), 24);

        Assert.Equal(today - 1, s_clock.EntryAt(Time("2026-12-25T14:59:00Z"), 24));
    }

    [Fact]
    public void Each_start_of_a_day_runs_its_own_entry()
    {
        DateTimeOffset day = Time("2026-12-24T12:00:00Z");
        TimeSpan?[] starts = s_clock.StartsOn(day, 24);
        DateTimeOffset midnight = Time("2026-12-23T22:00:00Z");

        for (int entry = 0; entry < starts.Length; entry++)
        {
            Assert.Equal(entry, s_clock.EntryAt(midnight + starts[entry]!.Value, 24));
        }
    }

    private static DateTimeOffset Time(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
}
