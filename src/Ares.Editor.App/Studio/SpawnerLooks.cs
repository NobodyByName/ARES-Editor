using Ares.Editor.Core.Names;

namespace Ares.Editor.App.Studio;

/// <summary>How the kinds of ARC spawners are shown.</summary>
public static class SpawnerLooks
{
    private static readonly (string Part, string Icon, string Color)[] s_kinds =
    [
        ("Frigate", "🚢", "#c0504d"), ("Boss", "👑", "#ff5d73"), ("Snitch", "🚨", "#ffd166"), ("Surveyor", "🔵", "#5fa8d3"), ("Turret", "🔫", "#b08968"), ("Sniper", "🎯", "#d9485f"),
        ("Monolith", "🌀", "#9d7bd8"), ("Kebab", "🐍", "#7ea35b"), ("AirSmall", "🛸", "#6fc7e8"), ("AirLarge", "🚁", "#3f8fd2"), ("GroundLarge", "🦿", "#e07b39"), ("GroundSmall", "🕷️", "#6fbf5e"), ("Snap", "📌", "#a0a0a0"),
    ];

    /// <summary>An emoji for a kind of spawner.</summary>
    /// <param name="spawnerClass">Its class.</param>
    /// <returns>The emoji.</returns>
    public static string IconOf(string spawnerClass) => Kind(spawnerClass).Icon;

    /// <summary>A colour for a kind of spawner.</summary>
    /// <param name="spawnerClass">Its class.</param>
    /// <returns>The colour.</returns>
    public static string ColorOf(string spawnerClass) => Kind(spawnerClass).Color;

    /// <summary>A kind of spawner in words.</summary>
    /// <param name="spawnerClass">Its class.</param>
    /// <returns>The words.</returns>
    public static string NameOf(string spawnerClass)
    {
        ArgumentNullException.ThrowIfNull(spawnerClass);
        bool late = spawnerClass.Contains("Delayed", StringComparison.Ordinal);
        string bare = spawnerClass.Replace("BP_", string.Empty, StringComparison.Ordinal).Replace("Delayed", string.Empty, StringComparison.Ordinal);
        string rest = bare.Contains("Spawner_", StringComparison.Ordinal) ? bare[(bare.IndexOf("Spawner_", StringComparison.Ordinal) + "Spawner_".Length)..] : bare.Replace("StaticSpawner", string.Empty, StringComparison.Ordinal);
        string how = bare.StartsWith("Spline", StringComparison.Ordinal) ? "patrol" : bare.StartsWith("Snap", StringComparison.Ordinal) ? "fixed" : string.Empty;
        string words = Words.Of(rest);
        return $"{words}{(how.Length > 0 ? $" ({how})" : string.Empty)}{(late ? ", later wave" : string.Empty)}";
    }

    private static (string Part, string Icon, string Color) Kind(string spawnerClass)
    {
        (string Part, string Icon, string Color) other = (string.Empty, "📍", "#a0a0a0");
        return s_kinds.FirstOrDefault(kind => spawnerClass.Contains(kind.Part, StringComparison.Ordinal), other);
    }
}
