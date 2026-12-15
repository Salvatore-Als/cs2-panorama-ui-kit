using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using PanoramaUiKit.Shared.Api;
using PanoramaUiKit.Shared.Minimap;
using PanoramaUiKit.Shared.Squad;

namespace PanoramaUiKit.Demo;

public sealed partial class DemoPlugin
{
    private const float SquadTickSeconds = 0.2f;
    private const float SquadReviveSeconds = 5f;

    /// <summary>One round of the live scenario; it starts over until <c>off</c>.</summary>
    private const float SquadCycleSeconds = 24f;

    /// <summary>
    /// The squad list at the bottom left, above the money.
    /// <list type="bullet">
    /// <item><c>five</c> (default): you and four team mates, one in each state: alive, reviving, down, dead.</item>
    /// <item><c>ten</c>: ten rows, every colour.</item>
    /// <item><c>live</c>: a squad of five resent every 0.2 s, a 24 s scenario that starts over until <c>off</c>. Every
    /// state and change shows: health and armour draining and healing, a helmet lost, two knocks, two revives over
    /// 5 s (the fill runs on the client, the resends must not restart it), a death, and the dead one back next round.</item>
    /// </list>
    /// <c>off</c> takes it away. A size and a placement, in any order: <c>sm</c>, <c>md</c> (default), <c>lg</c>,
    /// <c>xl</c>; <c>radar</c> (default), <c>money</c>, <c>right</c>; <c>radar-sm|md|lg</c>, the kit minimap's size above it
    /// (<c>css_uikit_demo_squad ten xl right</c>, <c>css_uikit_demo_squad live radar-lg</c>).
    /// </summary>
    [ConsoleCommand("css_uikit_demo_squad", "Squad list at the bottom left. Arguments: five (default) | ten | live | off, sm | md | lg | xl, radar | money | right, radar-sm | radar-md | radar-lg.")]
    [CommandHelper(usage: "[five|ten|live|off] [sm|md|lg|xl] [radar|money|right] [radar-sm|md|lg]", whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDemoSquad(CCSPlayerController? player, CommandInfo command)
    {
        if (!TryKitFor(player, command, out IPanoramaUiKit kit, out CCSPlayerController target))
        {
            return;
        }

        string mode = "five";
        SquadSize size = SquadSize.Medium;
        SquadPlacement placement = SquadPlacement.UnderRadar;
        MinimapSize radar = MinimapSize.Medium;
        for (int i = 1; i < command.ArgCount; i++)
        {
            string arg = command.GetArg(i).ToLowerInvariant();
            if (SquadSizeOf(arg) is { } parsed)
            {
                size = parsed;
            }
            else if (SquadPlacementOf(arg) is { } at)
            {
                placement = at;
            }
            else if (arg.StartsWith("radar-") && SquadSizeOf(arg[6..]) is { } radarSize)
            {
                radar = radarSize switch
                {
                    SquadSize.Small => MinimapSize.Small,
                    SquadSize.Large or SquadSize.ExtraLarge => MinimapSize.Large,
                    _ => MinimapSize.Medium,
                };
            }
            else if (arg.Length > 0)
            {
                mode = arg;
            }
        }

        string loop = $"squad:{target.Slot}";
        StopLoop(loop);
        if (mode == "off")
        {
            kit.Squad.Hide(target, DemoLayouts.Squad);
            return;
        }

        if (mode == "live")
        {
            RunLiveSquadDemo(kit, target, loop, size, placement, radar);
            return;
        }

        kit.Squad.Show(target, new SquadOptions
        {
            Layout = DemoLayouts.Squad,
            Size = size,
            Placement = placement,
            RadarSize = radar,
            Members = mode == "ten" ? TenMembers(target) : FiveMembers(target),
        });
    }

    private static SquadPlacement? SquadPlacementOf(string arg) => arg switch
    {
        "radar" => SquadPlacement.UnderRadar,
        "money" => SquadPlacement.AboveMoney,
        "right" => SquadPlacement.Right,
        _ => null,
    };

    private static SquadSize? SquadSizeOf(string arg) => arg switch
    {
        "sm" => SquadSize.Small,
        "md" => SquadSize.Medium,
        "lg" => SquadSize.Large,
        "xl" => SquadSize.ExtraLarge,
        _ => null,
    };

    private static List<SquadMember> FiveMembers(CCSPlayerController self) =>
    [
        new() { Name = self.PlayerName, Health = 100, Armor = 100, Helmet = true, Self = true },
        new() { Name = "Bobinette", Health = 64, Armor = 42 },
        new() { Name = "xXSniperXx", State = SquadState.Reviving, ReviveSeconds = SquadReviveSeconds },
        new() { Name = "Alice", Health = 30, State = SquadState.Down },
        new() { Name = "Zed", Health = 0, State = SquadState.Dead },
    ];

    private static List<SquadMember> TenMembers(CCSPlayerController self) =>
    [
        .. FiveMembers(self),
        new() { Name = "Momo", Health = 88, Armor = 100, Helmet = true },
        new() { Name = "Lilou_FR", Health = 45, Armor = 67, Helmet = true },
        new() { Name = "Tank", Health = 100, Armor = 23 },
        new() { Name = "Pépito", Health = 18 },
        new() { Name = "Ghost", Health = 0, State = SquadState.Dead },
    ];

    /// <summary>The same five rows resent every tick while they change, the scenario looping until <c>off</c>.</summary>
    private void RunLiveSquadDemo(IPanoramaUiKit kit, CCSPlayerController target, string loop, SquadSize size, SquadPlacement placement, MinimapSize radar)
    {
        float elapsed = 0f;
        RunEvery(loop, SquadTickSeconds, () =>
        {
            if (!target.IsValid)
            {
                return false;
            }

            float t = elapsed % SquadCycleSeconds;
            kit.Squad.Show(target, new SquadOptions
            {
                Layout = DemoLayouts.Squad,
                Size = size,
                Placement = placement,
                RadarSize = radar,
                Members =
                [
                    LiveSelf(target.PlayerName, t),
                    LiveBobinette(t),
                    LiveSniper(t),
                    LiveAlice(t),
                    LiveTank(t),
                ],
            });

            elapsed += SquadTickSeconds;
            return true;
        });
    }

    /// <summary>You: hit and the helmet gone at 4 s, healing back from 14 s.</summary>
    private static SquadMember LiveSelf(string name, float t)
    {
        int health = t switch
        {
            < 4f => 100,
            < 14f => 55,
            _ => (int)Math.Min(100, 55 + (t - 14f) * 6),
        };

        if (t < 4f)
        {
            return new() { Name = name, Health = health, Armor = 100, Helmet = true, Self = true };
        }

        return new() { Name = name, Health = health, Armor = 40, Self = true };
    }

    /// <summary>Bobinette: hit until 3 s, down until 5 s, revived over 5 s, back up at 10 s, healing after.</summary>
    private static SquadMember LiveBobinette(float t) => t switch
    {
        < 3f => new() { Name = "Bobinette", Health = (int)(90 - t * 25), Armor = (int)Math.Max(0, 60 - t * 30) },
        < 5f => new() { Name = "Bobinette", Health = 15, State = SquadState.Down },
        < 10f => new() { Name = "Bobinette", State = SquadState.Reviving, ReviveSeconds = SquadReviveSeconds },
        _ => new() { Name = "Bobinette", Health = (int)Math.Min(80, 30 + (t - 10f) * 4) },
    };

    /// <summary>xXSniperXx: fine, down at 8 s, a long wait, revived from 13 s, up at 18 s.</summary>
    private static SquadMember LiveSniper(float t) => t switch
    {
        < 8f => new() { Name = "xXSniperXx", Health = 75, Armor = 100, Helmet = true },
        < 13f => new() { Name = "xXSniperXx", Health = 10, State = SquadState.Down },
        < 18f => new() { Name = "xXSniperXx", State = SquadState.Reviving, ReviveSeconds = SquadReviveSeconds },
        _ => new() { Name = "xXSniperXx", Health = 35 },
    };

    /// <summary>Alice: drains from 80 %, down at 7 s, nobody comes, dead at 12 s (alive again next round).</summary>
    private static SquadMember LiveAlice(float t) => t switch
    {
        < 7f => new() { Name = "Alice", Health = (int)Math.Max(5, 80 - t * 10), Armor = 100, Helmet = true },
        < 12f => new() { Name = "Alice", Health = 5, State = SquadState.Down },
        _ => new() { Name = "Alice", Health = 0, State = SquadState.Dead },
    };

    /// <summary>Tank: armour shredded first, then health, picks up a new vest and helmet at 20 s.</summary>
    private static SquadMember LiveTank(float t) => t switch
    {
        < 6f => new() { Name = "Tank", Health = 100, Armor = (int)Math.Max(0, 100 - t * 17) },
        < 20f => new() { Name = "Tank", Health = (int)Math.Max(40, 100 - (t - 6f) * 5) },
        _ => new() { Name = "Tank", Health = 40, Armor = 100, Helmet = true },
    };
}
