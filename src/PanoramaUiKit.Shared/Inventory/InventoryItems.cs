namespace PanoramaUiKit.Shared.Inventory;

/// <summary>
/// The items the bundled stylesheet has an icon for. Each name is a class <c>item-&lt;name&gt;</c> on
/// <c>inv_&lt;n&gt;_icon</c>, whose background is <c>panorama/images/custom_game/uikit/items/&lt;name&gt;.vsvg</c>.
/// A custom layout can add its own names. The icons and their CSS rules are written by <c>tools/inventory_icons.py</c>.
/// </summary>
public static class InventoryItems
{
    // Medical
    public const string Medkit = "medkit";
    public const string Bandage = "bandage";
    public const string Syringe = "syringe";
    public const string Pills = "pills";
    public const string Adrenaline = "adrenaline";
    public const string Painkillers = "painkillers";
    public const string Splint = "splint";
    public const string Defibrillator = "defibrillator";
    public const string EnergyDrink = "energy_drink";

    // Weapons
    public const string Pistol = "pistol";
    public const string Revolver = "revolver";
    public const string Smg = "smg";
    public const string Rifle = "rifle";
    public const string AssaultRifle = "assault_rifle";
    public const string Shotgun = "shotgun";
    public const string Sniper = "sniper";
    public const string Lmg = "lmg";
    public const string RocketLauncher = "rocket_launcher";
    public const string Flamethrower = "flamethrower";
    public const string Taser = "taser";
    public const string Crossbow = "crossbow";
    public const string Bow = "bow";
    public const string Arrow = "arrow";
    public const string Knife = "knife";
    public const string Machete = "machete";
    public const string Axe = "axe";
    public const string Bat = "bat";

    // Ammo
    public const string Ammo = "ammo";
    public const string AmmoPistol = "ammo_pistol";
    public const string AmmoRifle = "ammo_rifle";
    public const string AmmoShotgun = "ammo_shotgun";
    public const string AmmoSniper = "ammo_sniper";
    public const string Magazine = "magazine";
    public const string ArrowsQuiver = "arrows_quiver";

    // Throwables
    public const string Grenade = "grenade";
    public const string Smoke = "smoke";
    public const string Flashbang = "flashbang";
    public const string Molotov = "molotov";
    public const string Decoy = "decoy";
    public const string C4 = "c4";
    public const string Mine = "mine";
    public const string Claymore = "claymore";

    // Gear
    public const string Armor = "armor";
    public const string Helmet = "helmet";
    public const string Vest = "vest";
    public const string Backpack = "backpack";
    public const string GasMask = "gas_mask";
    public const string NightVision = "night_vision";
    public const string Binoculars = "binoculars";
    public const string Scope = "scope";
    public const string Radio = "radio";
    public const string Compass = "compass";
    public const string Map = "map";
    public const string Gps = "gps";
    public const string Parachute = "parachute";
    public const string Rope = "rope";
    public const string Toolbox = "toolbox";
    public const string Wrench = "wrench";
    public const string Lockpick = "lockpick";
    public const string Key = "key";
    public const string Keycard = "keycard";
    public const string Battery = "battery";
    public const string FlashlightOn = "flashlight_on";
    public const string FlashlightOff = "flashlight_off";
    public const string Lantern = "lantern";
    public const string Flare = "flare";
    public const string Campfire = "campfire";

    // Survival
    public const string Food = "food";
    public const string Water = "water";
    public const string CannedFood = "canned_food";
    public const string Meat = "meat";
    public const string Apple = "apple";
    public const string Coffee = "coffee";
    public const string Tent = "tent";
    public const string Fuel = "fuel";
    public const string Matches = "matches";

    // Misc
    public const string Coin = "coin";
    public const string Cash = "cash";
    public const string Gem = "gem";
    public const string Trophy = "trophy";
    public const string Crate = "crate";
    public const string Skull = "skull";
    public const string Eye = "eye";
    public const string Shield = "shield";
    public const string Lightning = "lightning";
    public const string Heart = "heart";

    // Powers
    public const string Fist = "fist";
    public const string Rewind = "rewind";
    public const string Ghost = "ghost";
    public const string Teleport = "teleport";
    public const string Speed = "speed";
    public const string Hourglass = "hourglass";

    // Abilities: named after what they show, so any power can use them
    public const string Web = "web";
    public const string FootstepMute = "footstep_mute";
    public const string Stab = "stab";
    public const string Pin = "pin";
    public const string Swap = "swap";
    public const string CrosshairWarp = "crosshair_warp";
    public const string TurtleShell = "turtle_shell";
    public const string Muscle = "muscle";
    public const string HealUp = "heal_up";
    public const string Drumstick = "drumstick";
    public const string Fangs = "fangs";
    public const string DoubleAxe = "double_axe";
    public const string BulletLine = "bullet_line";
    public const string MagazineInfinite = "magazine_infinite";
    public const string CatEye = "cat_eye";
    public const string GunDrop = "gun_drop";
    public const string GrenadeArc = "grenade_arc";
    public const string GrenadeCluster = "grenade_cluster";
    public const string GrenadeCycle = "grenade_cycle";
    public const string ToxicCloud = "toxic_cloud";
    public const string XRay = "x_ray";
    public const string Radar = "radar";
    public const string Eagle = "eagle";
    public const string GrenadeCamera = "grenade_camera";
    public const string Rotate360 = "rotate_360";

    public static readonly IReadOnlyList<string> All =
    [
        Medkit, Bandage, Syringe, Pills, Adrenaline, Painkillers, Splint, Defibrillator, EnergyDrink,
        Pistol, Revolver, Smg, Rifle, AssaultRifle, Shotgun, Sniper, Lmg, RocketLauncher, Flamethrower, Taser,
        Crossbow, Bow, Arrow, Knife, Machete, Axe, Bat,
        Ammo, AmmoPistol, AmmoRifle, AmmoShotgun, AmmoSniper, Magazine, ArrowsQuiver,
        Grenade, Smoke, Flashbang, Molotov, Decoy, C4, Mine, Claymore,
        Armor, Helmet, Vest, Backpack, GasMask, NightVision, Binoculars, Scope, Radio, Compass, Map, Gps,
        Parachute, Rope, Toolbox, Wrench, Lockpick, Key, Keycard, Battery, FlashlightOn, FlashlightOff,
        Lantern, Flare, Campfire,
        Food, Water, CannedFood, Meat, Apple, Coffee, Tent, Fuel, Matches,
        Coin, Cash, Gem, Trophy, Crate, Skull, Eye, Shield, Lightning, Heart,
        Fist, Rewind, Ghost, Teleport, Speed, Hourglass,
        Web, FootstepMute, Stab, Pin, Swap, CrosshairWarp, TurtleShell, Muscle, HealUp, Drumstick, Fangs, DoubleAxe, BulletLine,
        MagazineInfinite, CatEye, GunDrop, GrenadeArc, GrenadeCluster, GrenadeCycle, ToxicCloud, XRay, Radar, Eagle, GrenadeCamera, Rotate360
    ];

    /// <summary>Class of an item on <c>inv_&lt;n&gt;_icon</c>: <c>item-&lt;name&gt;</c>.</summary>
    public static string Class(string name) => $"item-{name}";

    /// <summary>
    /// Class of the same picture on a <c>.uikit-icon</c> panel (hint, status, loadout, randomizer): <c>icon-&lt;name&gt;</c>,
    /// from uikit_icons.css.
    /// </summary>
    public static string IconClass(string name) => $"icon-{name}";
}
