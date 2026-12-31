using Ares.Editor.Core.Names;

namespace Ares.Editor.App.Studio;

/// <summary>What the goals of quests and Trials ask for, in words.</summary>
public static class GoalWords
{
    /// <summary>The parameter with the item a goal is done with, or asks for.</summary>
    public const string Item = "Item";

    /// <summary>The parameter with the place a goal is done in.</summary>
    public const string Place = "POIVolume";

    /// <summary>The parameter with the part of an ARC to break.</summary>
    public const string Part = "ConstructablePart";

    /// <summary>The parameter that says whether damage to ARCs, raiders or both counts.</summary>
    public const string EnemyKind = "EnemyTargetType";

    /// <summary>The values of <see cref="EnemyKind"/>.</summary>
    public static IReadOnlyList<(string Value, string Title)> Enemies { get; } = [("1", "🤖 ARCs"), ("2", "🧍 Raiders"), ("3", "🤖🧍 ARCs and raiders")];

    /// <summary>An emoji and a name for what to do.</summary>
    /// <param name="type">The action's type.</param>
    /// <returns>Both.</returns>
    public static (string Icon, string Name) Action(string? type) => type switch
    {
        "Interact" => ("🖐️", "Use or search"),
        "VisitPOI" => ("📍", "Go to"),
        "Deliver" => ("📦", "Hand in"),
        "Obtain" => ("🎒", "Own"),
        "KillEnemy" => ("💥", "Destroy"),
        "Photo" => ("📷", "Photograph"),
        "Ping" => ("📢", "Ping"),
        "Damage" => ("🔫", "Damage"),
        "DestroyConstructablePart" => ("🧩", "Break a part"),
        "DamageInstance" => ("🎯", "Hit"),
        "HealInstance" => ("🩹", "Heal"),
        "Extract" => ("🚀", "Extract"),
        "MaxDamage" => ("💣", "Most damage with a single one"),
        "MultiKill" => ("🎳", "Destroy several with a single one"),
        "DamageWhileStandingOnArc" => ("🏇", "Damage while riding an ARC"),
        "ReceiveDamage" => ("🤕", "Take damage"),
        _ => ("🎯", Words.Of(type ?? "Goal")),
    };

    /// <summary>What a parameter means.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The words.</returns>
    public static string Parameter(string name) => name switch
    {
        Item => "🎒 With the item",
        Place => "📍 Place",
        "SquadMatesCount" => "👥 Squad counts",
        "MustBeFirstInteraction" => "🥇 Must be the first",
        "AllowRepeatInteractions" => "🔁 Same one again",
        "ExtractionRequired" => "🚀 Must extract",
        "SquadMatePhotosCount" => "👥 Squad photos count",
        "SecondsLeftInRound" => "⏳ Seconds left in the raid",
        "ExcludeSquadDamage" => "👥 Without the squad's damage",
        "ARCtoStandOn" => "🏇 The ARC to ride",
        "ExcludeStandingOnTargetDamage" => "🏇 Without damage to that ARC",
        Part => "🧩 The part to break",
        "EnvironmentalDamageSource" => "🌩️ What of the surroundings hurts",
        "Instigator" => "🤖 Who hurts the raider",
        _ => Words.Of(name),
    };

    /// <summary>Whether a parameter is a plain number and not the id of a thing.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>True if so.</returns>
    public static bool IsNumber(string name) => name is "CameraMode" or "SecondsLeftInRound" or "InstigatorTargetType";

    /// <summary>Whether a parameter only shows with the rest of the details.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="value">Its value.</param>
    /// <returns>True if so.</returns>
    public static bool IsDetail(string name, string value) => value is "true" or "false" || IsNumber(name);
}
