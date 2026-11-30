namespace PanoramaUiKit.Shared.Minimap;

/// <summary>
/// Marker kinds and states the bundled stylesheet has a rule for: <c>kind-&lt;name&gt;</c> and
/// <c>state-&lt;name&gt;</c> on <c>mm_mark_&lt;m&gt;</c>. A custom layout can add its own.
/// Kinds also set the stacking order: self over mate over ping over boss over npc over loot.
/// </summary>
public static class MinimapNames
{
    /// <summary>The player: an arrow, turned by <see cref="MinimapMark.Yaw"/>.</summary>
    public const string Self = "self";

    /// <summary>A teammate: a cyan arrow.</summary>
    public const string Mate = "mate";

    public const string Npc = "npc";
    public const string NpcBoss = "npc-boss";
    public const string Ping = "ping";
    public const string Loot = "loot";
    public const string Dot = "dot";

    /// <summary>Several markers in one: put the count in <see cref="MinimapMark.Label"/> ("x5").</summary>
    public const string Cluster = "cluster";

    // Map markers (uikit/minimap/marks, tools/minimap_marks.py). Loot is gold and at the bottom, npcs in the middle,
    // dangers and objectives just under ping.

    /// <summary>An opened crate, gold.</summary>
    public const string CrateOpen = "crate-open";

    /// <summary>A treasure chest, purple: rare loot.</summary>
    public const string Chest = "chest";

    /// <summary>A crate under a parachute, orange.</summary>
    public const string Airdrop = "airdrop";

    /// <summary>A box with a cross, green: heals.</summary>
    public const string Supply = "supply";

    /// <summary>A gun case, gold.</summary>
    public const string WeaponCrate = "weapon-crate";

    /// <summary>Three rounds on a box, gold.</summary>
    public const string AmmoBox = "ammo-box";

    /// <summary>A tied sack, gold.</summary>
    public const string Bag = "bag";

    /// <summary>A stack of coins, gold.</summary>
    public const string Coins = "coins";

    /// <summary>A skull, red: a death, a body.</summary>
    public const string Skull = "skull";

    /// <summary>Skull and crossbones, red.</summary>
    public const string SkullCrossbones = "skull-crossbones";

    /// <summary>A warning triangle, orange.</summary>
    public const string Danger = "danger";

    /// <summary>A starburst, red.</summary>
    public const string Explosion = "explosion";

    /// <summary>The biohazard trefoil, green: gas, radiation.</summary>
    public const string Biohazard = "biohazard";

    /// <summary>A flame, orange.</summary>
    public const string Fire = "fire";

    /// <summary>A figure with its arms out, green.</summary>
    public const string NpcZombie = "npc-zombie";

    /// <summary>A helmeted bust, red.</summary>
    public const string NpcSoldier = "npc-soldier";

    /// <summary>A bust with a coin, gold.</summary>
    public const string NpcMerchant = "npc-merchant";

    /// <summary>A paw print, orange.</summary>
    public const string NpcAnimal = "npc-animal";

    /// <summary>A robot head, blue.</summary>
    public const string NpcRobot = "npc-robot";

    /// <summary>A ghost, white.</summary>
    public const string NpcGhost = "npc-ghost";

    /// <summary>A bust on a shield, blue.</summary>
    public const string NpcGuard = "npc-guard";

    /// <summary>A waving flag, white (<see cref="Ping"/> is the orange one).</summary>
    public const string Flag = "flag";

    /// <summary>A bullseye, red.</summary>
    public const string Target = "target";

    /// <summary>An open door, green.</summary>
    public const string Exit = "exit";

    /// <summary>A house, white.</summary>
    public const string House = "house";

    /// <summary>A tent, white.</summary>
    public const string Tent = "tent";

    /// <summary>A car, blue.</summary>
    public const string Vehicle = "vehicle";

    /// <summary>A helicopter, blue.</summary>
    public const string Helicopter = "helicopter";

    /// <summary>A spiral, purple.</summary>
    public const string Portal = "portal";

    /// <summary>A star in a ring, orange.</summary>
    public const string Objective = "objective";

    /// <summary>A question mark, white: something unknown.</summary>
    public const string Question = "question";

    public static readonly IReadOnlyList<string> Kinds =
    [
        Self, Mate, Npc, NpcBoss, Ping, Loot, Dot, Cluster,
        CrateOpen, Chest, Airdrop, Supply, WeaponCrate, AmmoBox, Bag, Coins,
        Skull, SkullCrossbones, Danger, Explosion, Biohazard, Fire,
        NpcZombie, NpcSoldier, NpcMerchant, NpcAnimal, NpcRobot, NpcGhost, NpcGuard,
        Flag, Target, Exit, House, Tent, Vehicle, Helicopter, Portal, Objective, Question,
    ];

    /// <summary>Red and pulsing.</summary>
    public const string Downed = "downed";

    /// <summary>Faded.</summary>
    public const string Dead = "dead";

    /// <summary>Pulsing in its own colour.</summary>
    public const string Alerted = "alerted";

    public static readonly IReadOnlyList<string> States = [Downed, Dead, Alerted];
}
