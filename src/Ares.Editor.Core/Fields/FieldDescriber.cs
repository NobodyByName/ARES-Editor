using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Ares.Editor.Core.Names;

namespace Ares.Editor.Core.Fields;

/// <summary>
/// Works out how to show a field of a content file from its name and place: its name in words, its unit and its control.
/// The files keep their own units (centimetres, shares from 0 to 1); operators see metres and percent.
/// </summary>
public static partial class FieldDescriber
{
    /// <summary>The forces of the game, from none to the hardest.</summary>
    public static IReadOnlyList<FieldOption> Forces { get; } =
    [
        new("none", "None", "🚫"), new("verySmall", "Very small", "🪶"), new("small", "Small", "👉"), new("medium", "Medium", "👊"), new("heavy", "Heavy", "🔨"), new("veryHeavy", "Very heavy", "🚂"),
    ];

    private static readonly FieldOption[] s_flightSpeeds =
    [
        new("verySlow", "Very slow", "🐌"), new("slow", "Slow", "🐢"), new("normal", "Normal", "🚶"), new("fast", "Fast", "🏃"), new("veryFast", "Very fast", "⚡"),
    ];

    private static readonly Dictionary<string, FieldOption[]> s_choices = new(StringComparer.Ordinal)
    {
        ["placement"] = [new FieldOption("ground", "On the ground", "🫳"), new FieldOption("backpack", "In the backpack", "🎒")],
        ["firstSpawn"] = [new FieldOption("group", "Already there", "📍"), new FieldOption("airStrike", "Drops from the sky", "☄️")],
        ["category"] = [new FieldOption("explore", "Explore", "🧭"), new FieldOption("scavenge", "Scavenge", "🔎")],
        ["shape"] = [new FieldOption("Sphere", "Sphere", "⚪"), new FieldOption("Box", "Box", "📦")],
        ["hoverSpeed"] = s_flightSpeeds,
        ["transitHoverSpeed"] = s_flightSpeeds,
        ["recoverySpeed"] = s_flightSpeeds,
        ["push"] = [.. Forces],
        ["full"] = [.. Forces],
        ["weak"] = [.. Forces],
    };

    // Names that read better than their words, by the last name or the last two.
    private static readonly Dictionary<string, string> s_labels = new(StringComparer.Ordinal)
    {
        ["lethal"] = "Players can go down",
        ["healthFloor"] = "Lowest health",
        ["damageMultiplier"] = "Damage taken",
        ["carryExcessDamage"] = "Extra damage carries over",
        ["immunitySeconds"] = "Can't be hurt for",
        ["climaxSecondsBeforeEnd"] = "Last wave, before the end",
        ["bodyLifetimeSeconds"] = "Body stays for",
        ["keepSafePocketOnDeath"] = "Keep the safe pocket on death",
        ["headTop"] = "Head",
        ["legsBottom"] = "Legs",
        ["most"] = "Most at once",
        ["within"] = "Up to",
        ["perSecond"] = "Awareness",
        ["cullDistance"] = "Visible from",
        ["leftOut"] = "Objects no raid spawns",
        ["max"] = "Most",
        ["min"] = "Least",
        ["budget.max"] = "Budget",
        ["enabled"] = "Switched on",
        ["again"] = "Every time",
        ["turnMinutes"] = "Each slot lasts",
        ["dailyShift"] = "Slots later each day",
        ["utcOffsetHours"] = "Clock (UTC)",
        ["stormArcSight"] = "ARC sight in a storm",
        ["stormArcHearing"] = "ARC hearing in a storm",
        ["bump"] = "Awareness per noise",
        ["firstRoundPoints"] = "Points for the first raid",
        ["pointsPerLevel"] = "Points per level",
        ["storedRounds"] = "Raids of finds he keeps",
        ["foodQueue"] = "Food he can queue",
        ["openSeconds"] = "Time to open",
        ["removeEmptiedSeconds"] = "Empty wreck goes after",
        ["revealDelaySeconds"] = "First item shows after",
        ["craftTimeoutSeconds"] = "Silent crafter stops after",
        ["repairMultiplier"] = "Repair strength in a raid",
        ["survivalPerSecond"] = "Per second alive",
        ["extractionBonus"] = "Extraction bonus",
        ["damagePerPoint"] = "Per point of damage",
        ["knockdown"] = "Knockdown",
        ["durabilityPerHook"] = "Wear per hook",
        ["frontHalfAngle"] = "Sharp sight to each side",
        ["peripheralFactor"] = "Sight at the edges",
        ["instantIdentifyRadius"] = "Spots at once within",
        ["trackRange"] = "Keeps sight up to",
        ["concealmentLength"] = "Foliage that hides fully",
        ["sightRange"] = "Cone length",
        ["combatSightRange"] = "Cone length in combat",
        ["stampPerSecond"] = "Aim time stamp",
        ["laserUpdate"] = "Laser update",
        ["sensedSeconds"] = "Sensed at most this long ago",
        ["againSeconds"] = "Wait before the next",
        ["maxPerGroup"] = "Most per group",
        ["groupCaps"] = "Group caps",
        ["limiters"] = "Loot limiter zones",
        ["spawnerCount"] = "Containers per spawner",
        ["depotsRefill"] = "Supply depots refill",
        ["lettingGoSeconds"] = "Letting go takes",
        ["pushesThroughWalls"] = "Pushes through walls",
        ["gasThroughWalls"] = "Gas goes through walls",
        ["arcStunSeconds"] = "Jolt Mine stuns ARCs for",
        ["arcStunThrust"] = "Thrust a stunned ARC keeps",
        ["jumpSlowing"] = "Slowing of a jumped mine",
        ["defaultRadius"] = "Any other plant",
        ["ineffectiveShare"] = "“Ineffective” hit up to",
        ["maxFalloff"] = "Highest distance multiplier",
        ["largeArcBlastShare"] = "Blast damage big ARCs take",
        ["meleeFrameShare"] = "Melee damage to the frame",
        ["keepEscorts"] = "Spawn incomplete groups",
        ["leverSeconds"] = "Lever hold",
        ["canBeRaised"] = "Bridges can be raised",
        ["landings"] = "Probes land",
        ["noise"] = "ARCs hear breaches",
        ["downloadNoise"] = "ARCs hear downloads",
        ["awareness"] = "Awareness of the raider",
        ["roamRadius"] = "Roams within",
        ["frame"] = "To the frame",
        ["parent"] = "To the parent part",
        ["chance"] = "Chance",
        ["still"] = "Standing still",
        ["moving"] = "Moving",
        ["crouchedStill"] = "Crouched, still",
        ["crouchedMoving"] = "Crouched, moving",
        ["idle"] = "Idle",
        ["alert"] = "Alert",
        ["combat"] = "In combat",
        ["onTopSeconds"] = "Throws riders off after",
    };

    private static readonly Dictionary<string, (string Title, string Icon)> s_groups = new(StringComparer.Ordinal)
    {
        ["movement"] = ("Flight", "🛸"),
        ["rolling"] = ("Rolling", "🛞"),
        ["crawling"] = ("Movement", "🕷️"),
        ["walking"] = ("Walking", "🦿"),
        ["standing"] = ("Stance", "🗼"),
        ["awareness"] = ("Senses", "👁️"),
        ["damage"] = ("Self damage", "💢"),
        ["shooting"] = ("Shooting", "🔫"),
        ["flame"] = ("Flamethrower", "🔥"),
        ["selfDestruct"] = ("Self-destruct", "💣"),
        ["ram"] = ("Charge", "🐏"),
        ["shrapnel"] = ("Shrapnel", "💥"),
        ["barrage"] = ("Barrage", "🎯"),
        ["shotgun"] = ("Shotgun", "🧨"),
        ["bodyHits"] = ("Body slam", "🧱"),
        ["throwOff"] = ("Throws riders off", "🤸"),
        ["pounce"] = ("Pounce", "🦘"),
        ["shockwaves"] = ("Shockwaves", "〰️"),
        ["jump"] = ("Leap", "⤴️"),
        ["lasers"] = ("Lasers", "🔦"),
        ["shield"] = ("Shield dome", "🛡️"),
        ["stomp"] = ("Stomp", "🦶"),
        ["trample"] = ("Trample", "👣"),
        ["reinforcement"] = ("Calls allies", "📢"),
        ["backup"] = ("Calls allies", "📢"),
        ["staggers"] = ("Staggers", "😵"),
        ["physics"] = ("Body & thrusters", "⚙️"),
        ["contact"] = ("Bumping into others", "💫"),
        ["pathing"] = ("Path finding", "🧭"),
        ["engagement"] = ("Alert & combat flight", "⚔️"),
        ["sight"] = ("Sight", "👁️"),
        ["visibility"] = ("How visible players are", "🫥"),
        ["hearing"] = ("Hearing", "👂"),
        ["ranges"] = ("How far it hears", "📡"),
        ["worldNoises"] = ("Loud events", "🚨"),
        ["alertness"] = ("Staying alert", "⏰"),
        ["groupShare"] = ("Warns its group", "🗣️"),
        ["distress"] = ("Comes to help", "🆘"),
        ["sightHalfAngles"] = ("Cone width to each side", "📐"),
        ["targetHeights"] = ("Looks at", "📏"),
        ["start"] = ("When it attacks", "🟢"),
        ["timing"] = ("Timing", "⏱️"),
        ["interrupt"] = ("When it stops", "🛑"),
        ["aim"] = ("Aim", "🎯"),
        ["target"] = ("Hit capsule", "🧍"),
        ["audience"] = ("Who sees the effects", "👀"),
        ["grenades"] = ("Grenades", "💣"),
        ["missiles"] = ("Missiles", "🚀"),
        ["burn"] = ("Burn", "🔥"),
        ["groundFire"] = ("Fire left behind", "🔥"),
        ["grab"] = ("Holding on", "🫳"),
        ["leap"] = ("Leap", "🦘"),
        ["roam"] = ("Roaming", "🐾"),
        ["search"] = ("Searching", "🔍"),
        ["perch"] = ("Climbing to ceilings", "🧗"),
        ["hide"] = ("Hiding", "🫣"),
        ["maneuvers"] = ("Fighting positions", "♟️"),
        ["stance"] = ("Legs at rest", "🦵"),
        ["strides"] = ("Strides", "👟"),
        ["climbs"] = ("Speed on slopes", "⛰️"),
        ["limps"] = ("With legs lost", "🩼"),
        ["head"] = ("Head", "🤖"),
        ["hitMultipliers"] = ("Push by bullet force", "👊"),
        ["hitsPerSecond"] = ("Pushes per second", "🥁"),
        ["speeds"] = ("Speed presets", "🏎️"),
        ["collisionDamage"] = ("Damage by knock", "💥"),
        ["waves"] = ("ARC reinforcements", "🌊"),
        ["panels"] = ("Panels", "🎛️"),
        ["debris"] = ("Drop", "☄️"),
        ["departure"] = ("Departure", "🛫"),
        ["skyLights"] = ("Lights in the sky", "🌠"),
        ["smokeColumn"] = ("Smoke column", "🌫️"),
        ["raidEnd"] = ("End of the raid", "☠️"),
        ["landings"] = ("Huge landings", "☄️"),
        ["budget"] = ("Budget", "💰"),
        ["phases"] = ("Phases of a raid", "⏳"),
        ["activation"] = ("Waking up spawners", "⏰"),
        ["arrival"] = ("Arriving from the sky", "☄️"),
        ["airStrike"] = ("Group comes back", "☄️"),
        ["sneak"] = ("Single ARCs come back", "🥷"),
        ["mapFactors"] = ("Budget by map", "🗺️"),
        ["hitZones"] = ("Hit zones", "🎯"),
        ["downed"] = ("Going down", "🩸"),
        ["raiders"] = ("Fighting raiders", "⚔️"),
        ["raider"] = ("Pushing a raider", "🧍"),
        ["arc"] = ("Pushing an ARC", "🤖"),
        ["noise"] = ("Noise", "🔊"),
        ["peakSideSpeed"] = ("Fastest drift", "💨"),
        ["explosive"] = ("Explosions", "💥"),
        ["resistances"] = ("Resistances", "🛡️"),
        ["propagation"] = ("Damage passed on", "🔗"),
        ["preferParentPropagation"] = ("Parts that prefer their parent", "👪"),
        ["gains"] = ("Speed of noticing", "📈"),
        ["secondFlightSeconds"] = ("Second flight", "🌠"),
        ["limiterDefaults"] = ("Loot limiter defaults", "🧱"),
        ["shake"] = ("Shaking its head", "🌀"),
        ["tilt"] = ("Tilt", "↘️"),
        ["lean"] = ("Lean", "↗️"),
        ["stuck"] = ("When it is stuck", "🪤"),
        ["attack"] = ("Attack range", "🎯"),
        ["gap"] = ("Jumping gaps", "🕳️"),
        ["weights"] = ("What it prefers", "⚖️"),
    };

    private static readonly HashSet<string> s_advanced = new(StringComparer.Ordinal)
    {
        "physics", "pathing", "contact", "audience", "stance", "strides", "limps", "climbs", "activation", "target", "tilt", "shakeCurve", "brokenThrusterSpeedMultipliers", "brokenThrusterMultipliers", "corners", "thrusters",
    };

    /// <summary>How to show a field.</summary>
    /// <param name="file">The content file's name.</param>
    /// <param name="path">The member names that lead to it, without list positions.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The description.</returns>
    public static FieldSpec Describe(string file, IReadOnlyList<string> path, JsonNode? value)
    {
        ArgumentNullException.ThrowIfNull(path);
        string name = path.Count > 0 ? path[^1] : string.Empty;
        string parent = path.Count > 1 ? path[^2] : string.Empty;
        string? help = FieldGuide.Find(file, path);
        string label = Label(name, parent);
        switch (value?.GetValueKind())
        {
            case JsonValueKind.True or JsonValueKind.False:
                return new FieldSpec(label, FieldKind.Toggle) { Help = help };
            case JsonValueKind.String:
                string text = value.GetValue<string>();
                if (text.StartsWith("DA_Item_", StringComparison.Ordinal))
                {
                    return new FieldSpec(label, FieldKind.Item) { Help = help };
                }

                IReadOnlyList<FieldOption>? options = file == "bullet-impacts.json" ? Forces : s_choices.GetValueOrDefault(name);
                return options?.Any(option => option.Value == text) == true
                    ? new FieldSpec(label, FieldKind.Choice) { Help = help, Options = options }
                    : new FieldSpec(label, FieldKind.Text) { Help = help };
            default:
                return Numeric(file, path, name, parent, label) with { Help = help };
        }
    }

    /// <summary>How to show a group of fields.</summary>
    /// <param name="file">The content file's name.</param>
    /// <param name="path">The member names that lead to it, without list positions.</param>
    /// <returns>The description.</returns>
    public static GroupSpec DescribeGroup(string file, IReadOnlyList<string> path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string name = path.Count > 0 ? path[^1] : string.Empty;
        (string title, string icon) = s_groups.TryGetValue(name, out (string Title, string Icon) known) ? known : (Label(name, path.Count > 1 ? path[^2] : string.Empty), string.Empty);
        return new GroupSpec(title, icon, FieldGuide.Find(file, path), s_advanced.Contains(name));
    }

    /// <summary>A member's name in words, without the unit it ends with.</summary>
    /// <param name="name">The name.</param>
    /// <param name="parent">The name of the group it is in.</param>
    /// <returns>The words.</returns>
    public static string Label(string name, string parent = "")
    {
        ArgumentNullException.ThrowIfNull(name);
        if (s_labels.TryGetValue($"{parent}.{name}", out string? special) || s_labels.TryGetValue(name, out special))
        {
            return special;
        }

        if (name.Contains('_', StringComparison.Ordinal) || name.Contains('.', StringComparison.Ordinal))
        {
            return name.Contains('.', StringComparison.Ordinal) ? Words.OfTag(name) : Words.Of(name);
        }

        string bare = UnitWord().Replace(name, string.Empty);
        return Words.OfMember(bare.Length > 0 ? bare : name);
    }

    private static FieldSpec Numeric(string file, IReadOnlyList<string> path, string name, string parent, string label)
    {
        if (Special(file, path, name, parent, label) is { } special)
        {
            return special;
        }

        if (name is not ("min" or "max") || parent.Length == 0 || parent == "budget")
        {
            return Usual(path, name, parent, label);
        }

        // The ends of a range have the unit of the range.
        string[] range = [.. path.Take(path.Count - 1)];
        string above = path.Count > 2 ? path[^3] : string.Empty;
        return Special(file, range, parent, above, label) ?? Usual(range, parent, above, label);
    }

    // Places where a name means something else than it usually does.
    private static FieldSpec? Special(string file, IReadOnlyList<string> path, string name, string parent, string label)
    {
        FieldSpec number = new(label, FieldKind.Number);
        FieldSpec percent = new(label, FieldKind.Percent) { Unit = "%", Scale = 100 };
        if (parent is "resistances" or "propagation" or "preferParentPropagation" || path.Contains("resistances", StringComparer.Ordinal) || path.Contains("propagation", StringComparer.Ordinal))
        {
            return percent with { Min = path.Contains("resistances", StringComparer.Ordinal) ? -100 : 0 };
        }

        if (parent is "limps" or "climbs" && name is "speed" or "height" or "share")
        {
            return percent with { Max = 120 };
        }

        if (parent.Contains("Multipliers", StringComparison.Ordinal) || name is "homePointSpacing" or "gapDetour" or "targetStickiness" or "additionalForceMultiplier")
        {
            return number with { Unit = "×" };
        }

        if (file == "arc-loot.json" || (parent is "amount" or "stacks" or "extraStacks" or "draws"))
        {
            return Time().IsMatch(name) ? number with { Unit = "s" } : number;
        }

        // The loot contents give the durability in percent, not as a share.
        if (file == "loot-contents.json" && name == "durability")
        {
            return number with { Unit = "%" };
        }

        return null;
    }

    private static FieldSpec Usual(IReadOnlyList<string> path, string name, string parent, string label)
    {
        FieldSpec number = new(label, FieldKind.Number);
        FieldSpec metres = number with { Unit = "m", Scale = 0.01m };
        if (parent is "ranges" or "worldNoises" or "targetHeights" or "radii" || name is "defaultRadius")
        {
            return metres;
        }

        if (parent is "sightHalfAngles" or "sightAngles")
        {
            return number with { Unit = "°" };
        }

        return name switch
        {
            _ when Share().IsMatch(name) => new FieldSpec(label, FieldKind.Percent) { Unit = "%", Scale = 100 },
            _ when Time().IsMatch(name) || name.EndsWith("SecondsBeforeEnd", StringComparison.Ordinal) => number with { Unit = "s" },
            _ when Minutes().IsMatch(name) => number with { Unit = "min" },
            _ when name.EndsWith("Hours", StringComparison.Ordinal) => number with { Unit = "h" },
            _ when name is "rotationSpeed" || (name == "turnRate" && path[0] is "movement" or "rolling") => number with { Unit = "rad/s" },
            _ when Angle().IsMatch(name) => number with { Unit = "°" },
            "turnRate" or "maxYawRate" or "rate" => number with { Unit = "°/s" },
            _ when name.EndsWith("jerk", StringComparison.Ordinal) => metres with { Unit = "m/s³" },
            _ when Acceleration().IsMatch(name) => name == "yawAcceleration" ? number with { Unit = "°/s²" } : metres with { Unit = "m/s²" },
            _ when Speed().IsMatch(name) => metres with { Unit = "m/s" },
            _ when Length().IsMatch(name) => metres,
            _ when name.EndsWith("PerSecond", StringComparison.Ordinal) || name == "perSecond" => number with { Unit = "/s" },
            "mass" => number with { Unit = "kg" },
            _ when Factor().IsMatch(name) => number with { Unit = "×" },
            _ => number,
        };
    }

    [GeneratedRegex("(?<=[a-z])(Seconds|Degrees|Minutes|Hours|Cm|PerSecond)$")]
    private static partial Regex UnitWord();

    [GeneratedRegex("(Share|Chance|chance|share|[bB]ounciness|stormArcSight|stormArcHearing|peripheralFactor|extractionBonus|durabilityPerHook|^durability|repairMultiplier|headTop|legsBottom|arcStunThrust|jumpSlowing|sightClearness)$|^sideSpeedShares$")]
    private static partial Regex Share();

    [GeneratedRegex("([sS]econds|[iI]nterval|^maxAge)$|^afterLateJoinsSeconds$")]
    private static partial Regex Time();

    [GeneratedRegex("[mM]inutes$")]
    private static partial Regex Minutes();

    [GeneratedRegex("(Angle|Angles|[dD]egrees|Tilt|Lean|Leans|Slope|^slope|^yaw|^rotation|maxBank|Pitch|^tip|^lean|gunTilt|settledTilt)$")]
    private static partial Regex Angle();

    [GeneratedRegex("([aA]cceleration|^deceleration|[bB]raking|^gravity|^grip)$")]
    private static partial Regex Acceleration();

    [GeneratedRegex("([sS]peed|Speeds|^speedRange|^throwRise)$")]
    private static partial Regex Speed();

    [GeneratedRegex("(Distance|Radius|Range|Height|Heights|Radii|LookAhead|Spacing|Margin|Drop|Reach|^distance|^radius|^range|^height|^halfHeight|^spacing|^within|^reach|^clearance|^detourMargin|^concealmentLength|^forward|^right|^ahead|^rise|^lift|^bob|^sway|^sag|^belly|^waveDistance|RadiusCm|^dormantDistance|^location)$")]
    private static partial Regex Length();

    [GeneratedRegex("([mM]ultiplier|[fF]actor|^scale)$")]
    private static partial Regex Factor();
}
