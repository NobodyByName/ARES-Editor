using System.Globalization;
using Ares.Editor.App.Editing;
using Ares.Editor.Core.Matching;
using Ares.Editor.Core.Names;

namespace Ares.Editor.App.Studio;

/// <summary>The emoji and colours that stand for things. The game's own icons are not shipped with the editor.</summary>
public static class Looks
{
    // The first word found in a thing's name decides, so more telling words come first.
    private static readonly (string Word, string Icon)[] s_words =
    [
        ("lemon", "🍋"), ("apricot", "🍑"), ("agave", "🪴"), ("prickly", "🌵"), ("mushroom", "🍄"), ("olive", "🫒"), ("moss", "🌿"), ("berries", "🫐"), ("candleberr", "🫐"), ("fruit", "🍹"), ("juice", "🧃"),
        ("seeds", "🌱"), ("honey", "🍯"), ("pasta", "🍝"), ("coffee", "☕"), ("snack", "🍫"), ("bread", "🍞"), ("recorder", "🪈"), ("flute", "🪈"), ("guitar", "🎸"), ("banjo", "🪕"), ("accordion", "🪗"),
        ("bandage", "🩹"), ("adrenal", "💉"), ("syringe", "💉"), ("sterilized", "💉"), ("defib", "⚡"), ("shield", "🛡️"), ("binocular", "🔭"), ("camera", "📷"), ("zipline", "🚡"), ("snap hook", "🪝"), ("grappling", "🪝"),
        ("barricade", "🚧"), ("door blocker", "🚪"), ("flare", "🧨"), ("light stick", "🔦"),("firecracker", "🎆"), ("smoke", "🌫️"), ("gas", "☁️"), ("mine", "🕳️"), ("trap", "🪤"), ("key", "🔑"), ("raider hatch", "🔑"), ("security code", "🔢"),
        ("blueprint", "📘"), ("battery", "🔋"), ("powercell", "🔋"), ("power cell", "🔋"), ("wire", "🧵"), ("cable", "🔌"), ("circuit", "📟"), ("electrical", "🔌"), ("processor", "🧠"), ("sensor", "📡"), ("magnet", "🧲"), ("motor", "⚙️"),
        ("mechanical", "⚙️"), ("gear", "⚙️"), ("spring", "🌀"), ("duct tape", "🩹"), ("plastic", "🧴"), ("rubber", "⚫"), ("chemical", "🧪"), ("canister", "🫙"), ("oil", "🛢️"), ("explosive", "🧨"), ("fabric", "🧶"), ("metal", "🔩"),
        ("steel", "🔩"), ("alloy", "🔩"), ("clock", "⏰"), ("watch", "⌚"), ("lamp", "💡"), ("light bulb", "💡"), ("bulb", "💡"), ("book", "📕"), ("tape", "📼"), ("toy", "🧸"), ("duck", "🦆"), ("cat", "🐈"), ("dog", "🐕"), ("radio", "📻"),
        ("laptop", "💻"), ("computer", "🖥️"), ("phone", "📱"), ("fan", "🌀"), ("vase", "🏺"), ("statue", "🗿"), ("painting", "🖼️"), ("poster", "🖼️"), ("candle", "🕯️"), ("feather", "🪶"), ("rosary", "📿"), ("coins", "🪙"), ("credit", "🪙"),
        ("token", "🎟️"), ("cred", "🎟️"), ("rose", "🌹"), ("shell", "🐚"), ("bottle", "🍾"), ("pan", "🍳"), ("toaster", "🍞"), ("microwave", "📦"), ("humidifier", "💧"), ("water", "💧"), ("skill point", "⭐"), ("experience", "⭐"),
    ];

    private static readonly (string Tag, string Icon)[] s_categories =
    [
        ("Firearm.Pistol", "🔫"), ("Firearm.HandCannon", "🔫"), ("Firearm.SniperRifle", "🎯"), ("Firearm.Special", "🔆"), ("Firearm.Shotgun", "💥"), ("Firearm", "🔫"), ("RiflePayload", "🟡"), ("Modification", "🔭"), ("Armor", "🛡️"),
        ("Augment", "🎒"), ("Utility.Key", "🔑"), ("Utility.Grenade", "💣"), ("Utility.Mine", "🕳️"), ("Utility.Regenerative", "💊"), ("Utility", "🧰"), ("Gadget", "🧰"), ("Recipe.OutpostFurniture", "🛋️"), ("Recipe.ItemSkin", "🎨"), ("Recipe", "📘"),
        ("Currency", "🪙"), ("Generator", "🏗️"), ("Research", "🔬"), ("Misc.Trinket", "💎"), ("Misc.Nature", "🌿"), ("CraftingMaterial.Recyclable", "♻️"), ("CraftingMaterial.Refined", "🧱"), ("CraftingMaterial", "🔩"), ("Misc.StudyItem", "🔍"),
    ];

    private static readonly string[] s_byCategory =
    [
        "🚀", "🔫", "💊", "🟡", "🟡", "🟡", "💣", "🪤", "🔭", "🧰", "🛡️", "🔩", "🎒", "🔩", "📦", "🔪", "🏗️", "🪙", "📘", "🔬", "✊", "🎒",
    ];

    /// <summary>An emoji for a thing.</summary>
    /// <param name="thing">The thing.</param>
    /// <returns>The emoji.</returns>
    public static string Icon(GameThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        switch (thing.Kind)
        {
            case ThingKind.Skill:
                return "⭐";
            case ThingKind.Map:
                return "🗺️";
            case ThingKind.Quest:
                return "📜";
            case ThingKind.Goal:
                return "🎯";
            case ThingKind.Unlock:
                return "🔓";
            case ThingKind.Trader:
                return ContentNames.Traders.FirstOrDefault(trader => trader.Id == thing.Id)?.Icon ?? "🧑";
            case ThingKind.Slot:
                return "🔲";
            case ThingKind.Target:
                return "📍";
            case ThingKind.Project:
                return "🏛️";
            case ThingKind.Furniture:
                return "🛋️";
            case ThingKind.Room:
                return "🏠";
            case ThingKind.Product:
                return "🛍️";
            case ThingKind.Arc:
                return "🤖";
            case ThingKind.Condition:
                return MapConditions.Of(thing.TechnicalName ?? string.Empty).Icon;
            case ThingKind.Group:
                return QuestGroups.Enemies.Contains(thing) ? "🤖" : QuestGroups.Parts.Contains(thing) ? "🧩" : !QuestGroups.Items.Contains(thing) ? "🗂️" : thing.Name.Contains("grenade", StringComparison.OrdinalIgnoreCase) ? "💣" : "🔫";
            case ThingKind.Trial:
                return "🏅";
            case ThingKind.Pass:
                return "🎫";
            case ThingKind.Cosmetic:
                return SlotIcon(thing.Slot);
            case ThingKind.Unknown:
                return thing is { Id: 0, TechnicalName: null } ? "▫️" : "❔";
        }

        string? known = IconOfTags(thing.Tags);
        bool crafted = known is "🔫" or "🎯" or "🔆" or "💥" or "🛋️" or "🎨" or "📘" or "🏗️" or "🎒" or "🔑" or "🔭";
        string? named = crafted ? null : s_words.FirstOrDefault(entry => HasWord(thing.Name, entry.Word)).Icon;
        return named ?? known ?? (thing.Category >= 0 && thing.Category < s_byCategory.Length ? s_byCategory[thing.Category] : "📦");
    }

    // Only where a word starts: an amplification module is no cat.
    private static bool HasWord(string name, string word)
    {
        int at = name.IndexOf(word, StringComparison.OrdinalIgnoreCase);
        return at == 0 || (at > 0 && !char.IsLetter(name[at - 1]));
    }

    /// <summary>An emoji for a place on a raider or on Scrappy where a cosmetic goes.</summary>
    /// <param name="slot">The slot's name (<c>Outfit</c>), or null.</param>
    /// <returns>The emoji.</returns>
    public static string SlotIcon(string? slot) => slot switch
    {
        "Outfit" => "🧥",
        "Hair" => "💇",
        "FacialHair" => "🧔",
        "FaceStyle" => "🎭",
        "Face" => "🙂",
        "Body" => "🧍",
        "BackpackContainer" or "BackpackFrame" => "🎒",
        "BackpackCharm" => "🧸",
        "BackpackAttachment" => "📎",
        "RoosterOutfit" or "RoosterBody" => "🐓",
        "RaiderTool" => "⛏️",
        "Emote" => "🕺",
        "WeaponSkin" => "🎨",
        _ => "👕",
    };

    /// <summary>What to call a kind of container or item place: the last part of its tag in words.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The words.</returns>
    public static string KindName(string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (IsEverything(tag))
        {
            return "Everything";
        }

        // A lone letter only tells variants apart, so it follows the name of what varies.
        string[] parts = tag.Split('.');
        string last = Words.Of(parts[^1]);
        return parts[^1].Length == 1 && parts.Length > 1 ? $"{Words.Of(parts[^2])} {last}" : last;
    }

    // The tags every container and every loose item socket has.
    private static bool IsEverything(string tag) => string.Equals(tag, ContentProfiles.ContainerRoot, StringComparison.OrdinalIgnoreCase) || string.Equals(tag, ContentProfiles.LooseRoot, StringComparison.OrdinalIgnoreCase);

    /// <summary>An emoji for a loot tag, by its most telling part.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The emoji.</returns>
    public static string TagIcon(string tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (IsEverything(tag))
        {
            return "🌍";
        }

        (string Part, string Icon)[] parts =
        [
            ("Ammo", "🟡"), ("Healing", "🩹"), ("Shield", "🛡️"), ("Grenade", "💣"), ("Throwable", "💣"), ("Weapon", "🔫"), ("Firearm", "🔫"), ("Mod", "🔭"), ("Trinket", "💎"), ("Recyclable", "♻️"), ("Fridge", "🧊"), ("Refrigerator", "🧊"),
            ("GunParts", "🔩"), ("Research", "🔬"), ("Material", "🧱"), ("Nature", "🌿"), ("Residential", "🏠"), ("Medical", "🏥"), ("Commercial", "🏬"), ("Security", "🚨"), ("Tech", "💻"), ("Electrical", "⚡"), ("Mechanical", "⚙️"),
            ("Industrial", "🏭"), ("Raider", "🎒"), ("Vehicle", "🚗"), ("Car", "🚗"), ("Exodus", "🛰️"), ("Arc", "🤖"), ("Snow", "❄️"), ("Blueprint", "📘"), ("Key", "🔑"), ("Map", "🗺️"), ("Locker", "🔐"), ("Backpack", "🎒"), ("Husk", "🤖"),
        ];
        (string Part, string Icon) best = ("", "🏷️");
        int position = -1;
        foreach ((string part, string icon) in parts)
        {
            int at = tag.LastIndexOf(part, StringComparison.OrdinalIgnoreCase);
            if (at > position)
            {
                (position, best) = (at, (part, icon));
            }
        }

        return best.Icon;
    }

    /// <summary>The CSS class that colours a thing by its rarity.</summary>
    /// <param name="rarity">The rarity from 0 to 6.</param>
    /// <returns>The class.</returns>
    public static string RarityClass(int rarity) => string.Create(CultureInfo.InvariantCulture, $"rarity-{Math.Clamp(rarity, 0, 6)}");

    /// <summary>A large number with thin group separators, or a number with at most three decimals.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string Number(double value) => Math.Abs(value) >= 10_000 ? value.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ') : Display.Number(Math.Round(value, 3));

    /// <summary>A number for an attribute of an SVG or a style.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string Css(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>A length of time in the largest units that read well.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <returns>The text, for example <c>2 min 30 s</c>.</returns>
    public static string Time(double seconds)
    {
        if (seconds < 60)
        {
            return $"{Display.Number(seconds)} s";
        }

        double rest = seconds % 60;
        string minutes = string.Create(CultureInfo.InvariantCulture, $"{Math.Floor(seconds / 60):0} min");
        return rest == 0 ? minutes : $"{minutes} {Display.Number(rest)} s";
    }

    private static string? IconOfTags(IReadOnlyList<string> tags)
    {
        const string Prefix = "UI.ItemClassification.Category.";
        foreach ((string category, string icon) in s_categories)
        {
            if (tags.Any(tag => tag.StartsWith(Prefix + category, StringComparison.Ordinal)))
            {
                return icon;
            }
        }

        return null;
    }
}
