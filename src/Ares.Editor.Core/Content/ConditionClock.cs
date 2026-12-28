namespace Ares.Editor.Core.Content;

/// <summary>When the entries of the lists of <c>map-conditions.json</c> run, as the server works it out.</summary>
/// <param name="TurnMinutes">How long an entry runs.</param>
/// <param name="DailyShift">How many turns later the lists start each day.</param>
/// <param name="UtcOffsetHours">The clock's hours ahead of UTC.</param>
public sealed record ConditionClock(int TurnMinutes, int DailyShift, int UtcOffsetHours)
{
    private const long DaySeconds = 24 * 60 * 60;

    private long TurnSeconds => Math.Max(1, TurnMinutes) * 60L;

    /// <summary>The entry of a list that runs at a time.</summary>
    /// <param name="time">The time.</param>
    /// <param name="count">The list's length.</param>
    /// <returns>The entry's position.</returns>
    public int EntryAt(DateTimeOffset time, int count) => EntryOf(Turn(time), count);

    /// <summary>When each entry of a list next starts on the clock's day of a time.</summary>
    /// <param name="day">A time of that day.</param>
    /// <param name="count">The list's length.</param>
    /// <returns>The time of day for each entry; null for one that does not start that day.</returns>
    public TimeSpan?[] StartsOn(DateTimeOffset day, int count)
    {
        TimeSpan?[] starts = new TimeSpan?[count];
        long local = LocalSeconds(day);
        long midnight = local - Modulo(local, DaySeconds);
        for (long second = midnight + Modulo(-midnight, TurnSeconds); second < midnight + DaySeconds; second += TurnSeconds)
        {
            starts[EntryOf(second / TurnSeconds, count)] ??= TimeSpan.FromSeconds(second - midnight);
        }

        return starts;
    }

    private long Turn(DateTimeOffset time) => LocalSeconds(time) / TurnSeconds;

    private long LocalSeconds(DateTimeOffset time) => time.ToUnixTimeSeconds() + (UtcOffsetHours * 3600L);

    private int EntryOf(long turn, int count) => (int)Modulo(turn - (DailyShift * (turn * TurnSeconds / DaySeconds)), count);

    private static long Modulo(long value, long by) => ((value % by) + by) % by;
}
