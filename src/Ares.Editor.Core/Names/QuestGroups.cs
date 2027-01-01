namespace Ares.Editor.Core.Names;

/// <summary>
/// The groups of ARCs, items and ARC parts a goal of a quest or a Trial can name in place of a single one. A goal holds a number for each,
/// which no file of a server explains, so this repeats the numbers of ARES-Server's <c>QuestGroups</c>.
/// </summary>
public static class QuestGroups
{
    private const string EnemyTag = "Quest.Groups.Enemies.";
    private const string ItemTag = "Quest.Groups.Items.";
    private const string PartTag = "Part.Decorator.ID.";

    /// <summary>The groups of ARCs. The technical name of every group is its tag.</summary>
    public static IReadOnlyList<GameThing> Enemies { get; } =
    [
        Group(414712737, EnemyTag + "AllARC", "Any ARC"),
        Group(396135371, EnemyTag + "Flying", "Flying ARCs"),
        Group(-1036297175, EnemyTag + "Ground", "Ground ARCs"),
        Group(1527988154, EnemyTag + "Queen&Matriarch", "Queens and Matriarchs"),
        Group(-223952518, EnemyTag + "Bastion&Leaper&Rocketeer", "Bastions, Leapers and Rocketeers"),
        Group(-1240201443, EnemyTag + "Tick&Fireball&Pop", "Ticks, Fireballs and Pops"),
        Group(1389899795, EnemyTag + "ARCDealingFireDamage", "ARCs that deal fire damage"),
    ];

    /// <summary>The groups of items. Those of a single weapon hold every level of it.</summary>
    public static IReadOnlyList<GameThing> Items { get; } =
    [
        Group(-1667984521, ItemTag + "Grenade", "Any grenade"),
        Group(245433212, ItemTag + "StickyGrenade", "Sticky grenades"),
        Group(2065297926, ItemTag + "LightAmmoWeapon", "Light ammo weapons"),
        Group(642801527, ItemTag + "MediumAmmoWeapon", "Medium ammo weapons"),
        Group(-989972283, ItemTag + "HeavyAmmoWeapon", "Heavy ammo weapons"),
        Group(-262573609, ItemTag + "Shotguns", "Shotguns"),
        Group(-263835738, ItemTag + "ShotgunAmmoWeapon", "Shotgun ammo weapons"),
        Group(-1074467577, ItemTag + "WeaponBurstResearch", "Weapons of the burst research"),
        Group(-838460087, ItemTag + "SpecificWeapon.Anvil", "Any Anvil"),
        Group(-398670150, ItemTag + "SpecificWeapon.Kettle", "Any Kettle"),
        Group(-1942351881, ItemTag + "SpecificWeapon.Rascal", "Any Rascal"),
        Group(1366965753, ItemTag + "SpecificWeapon.Osprey", "Any Osprey"),
        Group(1922053211, ItemTag + "SpecificWeapon.Hairpin", "Any Hairpin"),
        Group(31087175, ItemTag + "SpecificWeapon.Rattler", "Any Rattler"),
        Group(879898612, ItemTag + "SpecificWeapon.Equalizer", "Any Equalizer"),
        Group(-1499020574, ItemTag + "SpecificWeapon.Hullcracker", "Any Hullcracker"),
    ];

    /// <summary>The kinds of ARC parts.</summary>
    public static IReadOnlyList<GameThing> Parts { get; } =
    [
        Group(1285824505, PartTag + "Leg", "Leg"),
        Group(-2000972627, PartTag + "Head", "Head"),
        Group(673744527, PartTag + "Thruster", "Thruster"),
    ];

    /// <summary>The group with a number.</summary>
    /// <param name="id">The number.</param>
    /// <returns>The group, or null when it is not a known one.</returns>
    public static GameThing? Find(long id) => Enemies.Concat(Items).Concat(Parts).FirstOrDefault(group => group.Id == id);

    private static GameThing Group(long id, string tag, string name) => new(id, tag, name, ThingKind.Group);
}
