using System.Text;

namespace Ares.Editor.Core.Names;

/// <summary>Turns technical names into words.</summary>
public static class Words
{
    private static readonly string[] s_prefixes =
    [
        "DA_Item_Salvage_Mat_", "DA_Item_Salvage_", "DA_Item_WeaponMod_", "DA_Item_", "DA_OI_", "DA_InteractQuest_LootArc_", "DA_InteractQuest_", "DA_QuestArea_POI_", "DA_QuestArea_",
        "DA_CharacterSkill_", "DA_Emote_", "DA_EnemyType_", "DA_Inventory_LF_", "DA_Inventory_", "DA_", "BP_Carryable_", "BP_SocketContainer_", "BP_", "StaticValueLootTable_", "EGT_StaticWorld_", "EGT_", "Online.RoundConfiguration.",
    ];

    /// <summary>A technical name in words: <c>DA_Item_BasicCamera</c> is <c>Basic Camera</c>.</summary>
    /// <param name="technicalName">The name.</param>
    /// <returns>The words.</returns>
    public static string Of(string technicalName)
    {
        ArgumentNullException.ThrowIfNull(technicalName);
        string prefix = Array.Find(s_prefixes, start => technicalName.StartsWith(start, StringComparison.Ordinal) && technicalName.Length > start.Length) ?? string.Empty;
        return Split(technicalName[prefix.Length..], capitals: true);
    }

    /// <summary>A member name in words: <c>firstDelaySeconds</c> is <c>First delay seconds</c>.</summary>
    /// <param name="member">The name.</param>
    /// <returns>The words, with a capital at the start only.</returns>
    public static string OfMember(string member)
    {
        string words = Split(member, capitals: false);
        return words.Length == 0 ? words : char.ToUpperInvariant(words[0]) + words[1..];
    }

    /// <summary>The last parts of a gameplay tag: <c>Item.Drop.Type.Salvage.Material.Rare</c> is <c>Salvage › Material › Rare</c>.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The words.</returns>
    public static string OfTag(string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        string[] known = ["Item.Drop.Type.", "Item.Drop.Category.", "Item.Drop.", "Socket.LootContainer.", "Socket.Loot.", "Socket.", "Loot.Container.", "Loot.Activity.", "UI.ItemClassification.Category.",
            "UI.ItemClassification.", "UI.Video.", "Part.Decorator.Group.", "Part.Decorator.ID.", "Part.Decorator.", "Quest.Groups.Items.", "Quest.Groups.Enemies.", "Quest.Groups."];
        string? prefix = Array.Find(known, start => tag.StartsWith(start, StringComparison.OrdinalIgnoreCase) && tag.Length > start.Length);
        string rest = prefix is null ? tag : tag[prefix.Length..];
        return string.Join(" › ", rest.Split('.').Select(part => Split(part, capitals: true)));
    }

    /// <summary>A small number in Roman numerals.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The numeral, or the number itself from 11 on.</returns>
    public static string Roman(int number) => number is > 0 and <= 10
        ? new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" }[number - 1]
        : number.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string Split(string name, bool capitals)
    {
        StringBuilder words = new();
        for (int index = 0; index < name.Length; index++)
        {
            char letter = name[index];
            if (letter is '_' or '-' or '.' or ' ')
            {
                Space(words);
                continue;
            }

            bool starts = index > 0 && char.IsUpper(letter) && (char.IsLower(name[index - 1]) || (index + 1 < name.Length && char.IsLower(name[index + 1]) && char.IsUpper(name[index - 1])));
            bool number = index > 0 && char.IsDigit(letter) && char.IsLetter(name[index - 1]) && !(index > 1 && name[index - 1] is 'T' or 'V');
            if (starts || number)
            {
                Space(words);
            }

            bool begins = words.Length == 0 || words[^1] == ' ';
            bool acronym = char.IsUpper(letter) && index + 1 < name.Length && char.IsUpper(name[index + 1]);
            words.Append(begins && capitals ? char.ToUpperInvariant(letter) : begins && !acronym && !capitals ? char.ToLowerInvariant(letter) : letter);
        }

        return words.ToString().Trim();
    }

    private static void Space(StringBuilder words)
    {
        if (words.Length > 0 && words[^1] != ' ')
        {
            words.Append(' ');
        }
    }
}
