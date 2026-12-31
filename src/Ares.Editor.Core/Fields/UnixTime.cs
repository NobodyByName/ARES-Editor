using System.Globalization;

namespace Ares.Editor.Core.Fields;

/// <summary>The dates of the content files, which are seconds since 1970 in UTC.</summary>
public static class UnixTime
{
    /// <summary>The end of what has none, as the shipped files write it: 2049-12-31.</summary>
    public const long NoEnd = 2_524_521_600;

    private const string Format = "yyyy-MM-dd'T'HH:mm";

    /// <summary>A date as a date input wants it.</summary>
    /// <param name="seconds">The seconds, or null.</param>
    /// <returns>The date and time in UTC, or an empty text for none.</returns>
    public static string Show(double? seconds) => seconds is >= 0 and < 253_402_300_800 ? DateTimeOffset.FromUnixTimeSeconds((long)seconds).ToString(Format, CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>Reads what a date input gives.</summary>
    /// <param name="text">The date and time in UTC.</param>
    /// <returns>The seconds, or null when it is no date from 1970 on.</returns>
    public static long? Read(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset date) && date.ToUnixTimeSeconds() is >= 0 and var seconds ? seconds : null;

    /// <summary>Whether something is open.</summary>
    /// <param name="start">Since when, or null for always.</param>
    /// <param name="end">Until when, or null for ever.</param>
    /// <param name="now">The time to look at.</param>
    /// <returns>A few words for it.</returns>
    public static string State(double? start, double? end, DateTimeOffset now)
    {
        long seconds = now.ToUnixTimeSeconds();
        return seconds < start ? $"Opens {Day(start.Value)}" : seconds >= end ? $"Ended {Day(end.Value)}" : end is < NoEnd ? $"Open until {Day(end.Value)}" : "Open";
    }

    /// <summary>The days something is open.</summary>
    /// <param name="start">When it starts.</param>
    /// <param name="end">When it ends.</param>
    /// <returns>Both days, with the year.</returns>
    public static string Days(double start, double end) => $"{DateTimeOffset.FromUnixTimeSeconds((long)start).ToString("d MMM", CultureInfo.InvariantCulture)} – {Day(end)}";

    private static string Day(double seconds) => DateTimeOffset.FromUnixTimeSeconds((long)seconds).ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
