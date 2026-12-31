using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Ares.Editor.Core.Content.Files;

/// <summary>The words of a file that holds them by language. What a language leaves out, the game shows in English.</summary>
public static partial class TextEdit
{
    /// <summary>The language every text exists in.</summary>
    public const string English = "en";

    /// <summary>Whether a text is the code of a language (<c>fr</c>, <c>pt-BR</c>).</summary>
    /// <param name="code">The text.</param>
    /// <returns>True if so.</returns>
    public static bool IsLanguage(string code) => LanguageCode().IsMatch(code);

    /// <summary>What a language is called.</summary>
    /// <param name="code">Its code.</param>
    /// <returns>Its English name, or the code when it is none .NET knows.</returns>
    public static string LanguageName(string code)
    {
        try
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(code, predefinedOnly: true);
            return culture.EnglishName;
        }
        catch (CultureNotFoundException)
        {
            return code;
        }
    }

    /// <summary>A text of a language.</summary>
    /// <param name="texts">The file.</param>
    /// <param name="language">The language (<c>pt-BR</c>).</param>
    /// <param name="path">The member names that lead to the text in the language.</param>
    /// <returns>The text, or null when the language leaves it out.</returns>
    public static string? Get(JsonNode? texts, string language, ReadOnlySpan<string> path)
    {
        JsonObject? node = JsonEdit.Group(texts, language);
        foreach (string name in path[..^1])
        {
            node = JsonEdit.Group(node, name);
        }

        return JsonEdit.Text(node, path[^1]);
    }

    /// <summary>Sets a text of a language.</summary>
    /// <param name="texts">The file.</param>
    /// <param name="language">The language.</param>
    /// <param name="path">The member names that lead to the text in the language.</param>
    /// <param name="text">The text; an empty one is taken out, with the groups it leaves empty.</param>
    public static void Set(JsonObject texts, string language, ReadOnlySpan<string> path, string? text)
    {
        List<(JsonObject Parent, string Name)> way = [];
        JsonObject node = texts;
        foreach (string name in (string[])[language, .. path[..^1]])
        {
            if (JsonEdit.Group(node, name) is not { } next)
            {
                node[name] = next = [];
            }

            way.Add((node, name));
            node = next;
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            JsonEdit.Set(node, path[^1], text);
            return;
        }

        node.Remove(path[^1]);

        // The language itself stays: the operator may have only begun it.
        foreach ((JsonObject parent, string name) in way.Skip(1).Reverse().TakeWhile(step => step.Parent[step.Name] is JsonObject { Count: 0 }))
        {
            parent.Remove(name);
        }
    }

    [GeneratedRegex("^[a-z]{2,3}(-[A-Za-z0-9]{2,8})*$")]
    private static partial Regex LanguageCode();
}
