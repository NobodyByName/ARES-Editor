namespace Ares.Editor.Core.Names;

/// <summary>How an ARC gets around, which decides its picture.</summary>
public enum ArcBody
{
    /// <summary>Small thruster drones.</summary>
    Drone,

    /// <summary>Large armed drones.</summary>
    HeavyDrone,

    /// <summary>Balls that roll.</summary>
    Ball,

    /// <summary>Small ones that crawl or hover over the ground.</summary>
    Crawler,

    /// <summary>Large ones on legs.</summary>
    Walker,

    /// <summary>The largest walkers.</summary>
    Boss,

    /// <summary>Those that stand where they are.</summary>
    Turret,
}

/// <summary>An ARC as the editor shows it.</summary>
/// <param name="Key">Its name in the content files (<c>wasp</c>).</param>
/// <param name="Name">Its name in the game.</param>
/// <param name="EnemyType">Its enemy type, as enemy tables and loot lists name it, or null when it is not known.</param>
/// <param name="Body">Its build.</param>
/// <param name="Threat">How dangerous it is, 1 to 5; only for sorting and colour.</param>
/// <param name="Summary">What it does, in a few words.</param>
public sealed record ArcKind(string Key, string Name, string? EnemyType, ArcBody Body, int Threat, string Summary);

/// <summary>The ARCs of the game, with the names ARES-Server's content files give them.</summary>
public static class ArcCatalog
{
    /// <summary>Every ARC, the weakest first within a build.</summary>
    public static IReadOnlyList<ArcKind> All { get; } =
    [
        new("snitch", "Snitch", "DA_EnemyType_SnitchDrone", ArcBody.Drone, 1, "Scans raiders and calls others in"),
        new("spotter", "Spotter", "DA_EnemyType_Pinger", ArcBody.Drone, 1, "Marks raiders for its allies"),
        new("wasp", "Wasp", "DA_EnemyType_LightDrone_02", ArcBody.Drone, 2, "Light gun drone"),
        new("firefly", "Firefly", "DA_EnemyType_EliteDrone_Flamethrower", ArcBody.Drone, 3, "Flamethrower drone"),
        new("hornet", "Hornet", "DA_EnemyType_LightDroneElite", ArcBody.Drone, 3, "Armored drone with stun bolts"),
        new("reclaimer", "Reclaimer", "DA_EnemyType_Courier", ArcBody.HeavyDrone, 1, "Unarmed, carries raiders up to the Frigate"),
        new("rocketeer", "Rocketeer", "DA_EnemyType_HeavyDroneMissile", ArcBody.HeavyDrone, 4, "Heavy missile drone"),
        new("vaporizer", "Vaporizer", "DA_EnemyType_HeavyDrone_Laser", ArcBody.HeavyDrone, 4, "Heavy laser drone"),
        new("turbine", "Turbine", "DA_EnemyType_Monolith", ArcBody.HeavyDrone, 4, "Lays mines, lands and sends lightning"),
        new("pop", "Pop", "DA_EnemyType_RollBot_Pop", ArcBody.Ball, 1, "Leaps and blows itself up"),
        new("fireball", "Fireball", "DA_EnemyType_RollBot_Flamethrower", ArcBody.Ball, 2, "Rolls up and burns"),
        new("comet", "Comet", "DA_EnemyType_Rollbot_Boom", ArcBody.Ball, 3, "Charges, then explodes"),
        new("surveyor", "Surveyor", "DA_EnemyType_RollBot", ArcBody.Ball, 2, "Shy scanner that rams"),
        new("tick", "Tick", "DA_EnemyType_Tick", ArcBody.Crawler, 1, "Drops from ceilings and holds on"),
        new("shredder", "Shredder", "DA_EnemyType_Runner", ArcBody.Crawler, 3, "Throws shrapnel all around"),
        new("skulker", "Skulker", "DA_EnemyType_Meerkat", ArcBody.Crawler, 3, "Shoots, hides, shoots again"),
        new("bully", "Bully", "DA_EnemyType_Tarragon_01", ArcBody.Walker, 4, "Grenades, shotgun and a charge"),
        new("leaper", "Leaper", "DA_EnemyType_BullCrab", ArcBody.Walker, 4, "Jumps far, lands hard"),
        new("bastion", "Bastion", "DA_EnemyType_Chonk", ArcBody.Walker, 4, "Walking heavy gun"),
        new("bombardier", "Bombardier", "DA_EnemyType_ChonkPlatform_Mortar", ArcBody.Walker, 4, "Walking mortar"),
        new("matriarch", "Matriarch", "DA_EnemyType_Spearmint", ArcBody.Boss, 5, "Missiles, shield dome and allies"),
        new("queen", "Queen", "DA_EnemyType_Peppermint", ArcBody.Boss, 5, "Lasers, grenades and shockwaves"),
        new("turret", "Turret", "DA_EnemyType_TurretEnemy", ArcBody.Turret, 1, "Fixed gun"),
        new("sentinel", "Sentinel", "DA_EnemyType_Sniper", ArcBody.Turret, 3, "Fixed long-range sniper"),
        new("frigatecannon", "Frigate cannon", "DA_EnemyType_Rose", ArcBody.Turret, 5, "Shells the ground below the ship"),
        new("hydra", "Hydra", "DA_EnemyType_Kebab_Gatling", ArcBody.Crawler, 4, "Not in ARES yet"),
    ];

    /// <summary>The ARC with a name of the content files, or null.</summary>
    /// <param name="key">The name.</param>
    /// <returns>The ARC, or null.</returns>
    public static ArcKind? Find(string key) => All.FirstOrDefault(arc => arc.Key == key);

    /// <summary>The ARC with an enemy type, or null.</summary>
    /// <param name="enemyType">The enemy type.</param>
    /// <returns>The ARC, or null.</returns>
    public static ArcKind? OfEnemyType(string enemyType) => All.FirstOrDefault(arc => arc.EnemyType == enemyType);
}
