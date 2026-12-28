namespace Ares.Editor.Core.Content;

/// <summary>How the experience a level needs grows from level to level.</summary>
public enum LevelCurveShape
{
    /// <summary>Every level needs the same.</summary>
    Flat,

    /// <summary>Every level needs a fixed amount more than the one before.</summary>
    Steady,

    /// <summary>Early levels are cheap and late ones cost a multiple: a power curve.</summary>
    Steep,

    /// <summary>Every level needs a fixed share more than the one before.</summary>
    Exponential,

    /// <summary>Slow growth at both ends, fast in the middle.</summary>
    Wave,

    /// <summary>Grows quickly at first, then levels off.</summary>
    LevelsOff,
}

/// <summary>Makes the experience totals of a level list from a few numbers.</summary>
public static class LevelCurve
{
    /// <summary>Most levels a list can have here.</summary>
    public const int MostLevels = 500;

    /// <summary>The totals each level needs: positive, and each above the one before, as the server requires.</summary>
    /// <param name="shape">The shape.</param>
    /// <param name="levels">How many levels, from 1 to <see cref="MostLevels"/>.</param>
    /// <param name="first">What the first level needs.</param>
    /// <param name="total">What the last level needs in total.</param>
    /// <param name="strength">How far the shape goes from flat, from 0 to 1.</param>
    /// <param name="round">What totals are rounded to, at least 1.</param>
    /// <returns>The totals. The last one is higher than <paramref name="total"/> only when there is no room for that many levels.</returns>
    public static long[] Totals(LevelCurveShape shape, int levels, long first, long total, double strength, long round)
    {
        int count = Math.Clamp(levels, 1, MostLevels);
        long unit = Math.Max(1, round);
        long[] totals = new long[count];
        totals[0] = Math.Max(1, first);
        double[] weights = [.. Enumerable.Range(1, count - 1).Select(level => Weight(shape, count == 2 ? 1 : (level - 1) / (double)(count - 2), Math.Clamp(strength, 0, 1)))];
        double sum = weights.Sum();

        // Every level takes at least one rounded step where the total allows it; the shape shares out the rest.
        double amount = Math.Max(0, total - totals[0]);
        long least = amount >= unit * (count - 1d) ? unit : 0;
        double shared = amount - (least * (count - 1d));
        double reached = 0;
        for (int index = 1; index < count; index++)
        {
            reached += weights[index - 1];
            long wanted = index == count - 1 ? total : totals[0] + (least * index) + ((long)Math.Round(shared * reached / sum / unit) * unit);
            totals[index] = Math.Max(wanted, totals[index - 1] + 1);
        }

        return totals;
    }

    // What the step at a place from 0 (the second level) to 1 (the last) weighs.
    private static double Weight(LevelCurveShape shape, double at, double strength) => shape switch
    {
        LevelCurveShape.Steady => 1 + (at * strength * 20),
        LevelCurveShape.Steep => 1 + (Math.Pow(at, 1.5 + (strength * 2.5)) * (5 + (strength * 60))),
        LevelCurveShape.Exponential => Math.Exp(at * strength * 7),
        LevelCurveShape.Wave => 1 + (strength * 15 / (1 + Math.Exp((0.5 - at) * 14))),
        LevelCurveShape.LevelsOff => 1 + (strength * 15 * (1 - Math.Exp(-at * 5))),
        _ => 1,
    };
}
