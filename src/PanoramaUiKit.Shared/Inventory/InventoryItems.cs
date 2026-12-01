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
    public const string MedicalCross = "medical_cross";
    public const string Heartbeat = "heartbeat";
    public const string Thermometer = "thermometer";
    public const string BloodBag = "blood_bag";
    public const string Vial = "vial";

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
    public const string Sword = "sword";
    public const string Katana = "katana";
    public const string Dagger = "dagger";
    public const string Spear = "spear";
    public const string Hammer = "hammer";
    public const string Shovel = "shovel";
    public const string Pickaxe = "pickaxe";
    public const string Crowbar = "crowbar";
    public const string Shuriken = "shuriken";
    public const string GrenadeLauncher = "grenade_launcher";
    public const string Mace = "mace";
    public const string Trident = "trident";
    public const string Scythe = "scythe";
    public const string Boomerang = "boomerang";
    public const string Slingshot = "slingshot";
    public const string Nunchaku = "nunchaku";
    public const string Minigun = "minigun";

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
    public const string Dynamite = "dynamite";
    public const string BearTrap = "bear_trap";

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
    public const string Boots = "boots";
    public const string Headset = "headset";
    public const string Watch = "watch";
    public const string Phone = "phone";
    public const string Laptop = "laptop";
    public const string Camera = "camera";
    public const string Drone = "drone";
    public const string Handcuffs = "handcuffs";
    public const string Padlock = "padlock";
    public const string Ladder = "ladder";
    public const string Briefcase = "briefcase";
    public const string Torch = "torch";
    public const string Megaphone = "megaphone";
    public const string Whistle = "whistle";
    public const string Anchor = "anchor";
    public const string Chain = "chain";
    public const string Screwdriver = "screwdriver";
    public const string Saw = "saw";
    public const string Pliers = "pliers";
    public const string Barrel = "barrel";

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
    public const string Fish = "fish";
    public const string Bread = "bread";
    public const string Mushroom = "mushroom";
    public const string Egg = "egg";
    public const string Carrot = "carrot";
    public const string Bone = "bone";
    public const string Wood = "wood";
    public const string Cheese = "cheese";
    public const string Pot = "pot";
    public const string FishingRod = "fishing_rod";
    public const string Banana = "banana";
    public const string Pizza = "pizza";
    public const string Burger = "burger";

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
    public const string Star = "star";
    public const string Crown = "crown";
    public const string Flag = "flag";
    public const string Bomb = "bomb";
    public const string Bell = "bell";
    public const string Gift = "gift";
    public const string Dice = "dice";
    public const string Book = "book";
    public const string Cog = "cog";
    public const string Potion = "potion";
    public const string Medal = "medal";
    public const string DogTag = "dog_tag";
    public const string Clock = "clock";
    public const string Envelope = "envelope";
    public const string Ticket = "ticket";
    public const string Lightbulb = "lightbulb";
    public const string MusicNote = "music_note";
    public const string Target = "target";
    public const string Rocket = "rocket";
    public const string Paw = "paw";
    public const string Footprints = "footprints";
    public const string Chest = "chest";

    // Powers
    public const string Fist = "fist";
    public const string Rewind = "rewind";
    public const string Ghost = "ghost";
    public const string Teleport = "teleport";
    public const string Speed = "speed";
    public const string Hourglass = "hourglass";
    public const string Wings = "wings";
    public const string Jump = "jump";
    public const string Clone = "clone";
    public const string EyeClosed = "eye_closed";
    public const string Snail = "snail";
    public const string Stun = "stun";

    // Elements
    public const string Fire = "fire";
    public const string Snowflake = "snowflake";
    public const string Drop = "drop";
    public const string Sun = "sun";
    public const string Moon = "moon";
    public const string Leaf = "leaf";
    public const string Wind = "wind";
    public const string Magnet = "magnet";
    public const string Explosion = "explosion";
    public const string Vortex = "vortex";
    public const string Cloud = "cloud";
    public const string Rain = "rain";
    public const string Wave = "wave";
    public const string Tree = "tree";
    public const string Mountain = "mountain";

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
        MedicalCross, Heartbeat, Thermometer, BloodBag, Vial,
        Pistol, Revolver, Smg, Rifle, AssaultRifle, Shotgun, Sniper, Lmg, RocketLauncher, Flamethrower, Taser,
        Crossbow, Bow, Arrow, Knife, Machete, Axe, Bat,
        Sword, Katana, Dagger, Spear, Hammer, Shovel, Pickaxe, Crowbar, Shuriken, GrenadeLauncher,
        Mace, Trident, Scythe, Boomerang, Slingshot, Nunchaku, Minigun,
        Ammo, AmmoPistol, AmmoRifle, AmmoShotgun, AmmoSniper, Magazine, ArrowsQuiver,
        Grenade, Smoke, Flashbang, Molotov, Decoy, C4, Mine, Claymore,
        Dynamite, BearTrap,
        Armor, Helmet, Vest, Backpack, GasMask, NightVision, Binoculars, Scope, Radio, Compass, Map, Gps,
        Parachute, Rope, Toolbox, Wrench, Lockpick, Key, Keycard, Battery, FlashlightOn, FlashlightOff,
        Lantern, Flare, Campfire,
        Boots, Headset, Watch, Phone, Laptop, Camera, Drone, Handcuffs, Padlock, Ladder,
        Briefcase, Torch, Megaphone, Whistle, Anchor, Chain, Screwdriver, Saw, Pliers, Barrel,
        Food, Water, CannedFood, Meat, Apple, Coffee, Tent, Fuel, Matches,
        Fish, Bread, Mushroom, Egg, Carrot, Bone, Wood, Cheese,
        Pot, FishingRod, Banana, Pizza, Burger,
        Coin, Cash, Gem, Trophy, Crate, Skull, Eye, Shield, Lightning, Heart,
        Star, Crown, Flag, Bomb, Bell, Gift, Dice, Book, Cog, Potion, Medal, DogTag,
        Clock, Envelope, Ticket, Lightbulb, MusicNote, Target, Rocket, Paw, Footprints, Chest,
        Fist, Rewind, Ghost, Teleport, Speed, Hourglass,
        Wings, Jump, Clone, EyeClosed, Snail, Stun,
        Fire, Snowflake, Drop, Sun, Moon, Leaf, Wind, Magnet, Explosion, Vortex,
        Cloud, Rain, Wave, Tree, Mountain,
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
