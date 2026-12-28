using System.Reflection;

namespace Ares.Editor.App;

/// <summary>
/// The editor's version: <c>YYYYMMDDNN</c> for release builds (set by the release workflow as <c>AresVersion</c>),
/// <c>dev</c> for every other build.
/// </summary>
internal static class EditorVersion
{
    private static readonly string s_current =
        typeof(EditorVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

    /// <summary>The version as shown to people: <c>v2026120101</c> for a release, the plain value otherwise.</summary>
    public static string Label { get; } = s_current.All(char.IsAsciiDigit) ? $"v{s_current}" : s_current;
}
