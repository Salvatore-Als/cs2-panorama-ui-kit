using System.Runtime.CompilerServices;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using PanoramaUiKit.Channels.Base;
using PanoramaUiKit.Internal;
using PanoramaUiKit.Shared.Common;
using PanoramaUiKit.Shared.Minimap;
using PanoramaUiKit.Shared.Squad;

namespace PanoramaUiKit.Channels;

internal sealed record SquadContent(IReadOnlyList<SquadMember> Members, SquadSize Size, SquadPlacement Placement, MinimapSize RadarSize, UiContent Extras) : BoxContent
{
    public override float Lifetime => 0f;
}

/// <summary>
/// The list of one squad layout (contract "squad"): one box, <c>sq_list</c>, and its rows <c>sq_&lt;n&gt;</c> top to
/// bottom. Every Show paints every row; the client state only sends what changed, so a list resent every tick costs
/// the members that moved.
///
/// A revive is a timed fill, as on the progress bars: <c>dur-N</c> on <c>sq_&lt;n&gt;_rev</c>, <c>run</c> one update
/// later, then the client fills it alone. It starts when a row turns <see cref="SquadState.Reviving"/> and runs on
/// while the row stays so; leaving the state drops both classes together, so the fill snaps back. A new start waits
/// <see cref="RestartSeconds"/> after the last drop, or the client may never see the reset.
/// </summary>
internal sealed class SquadChannel : AnchoredChannel<SquadContent>
{
    /// <summary>The one box.</summary>
    public const string Key = "list";

    /// <summary><c>step-0</c>..<c>step-20</c> on the health fill: 5 % a step.</summary>
    private const int Steps = 20;

    /// <summary>Measured minimum for an off-then-on class restart to reach the client.</summary>
    private const float RestartSeconds = 0.35f;

    /// <summary>Between the duration landing and <c>run</c>: the fill needs a frame at its start state.</summary>
    private const float RunGapSeconds = 0.12f;

    private readonly SquadLayout _layout;

    /// <summary>Each viewer's revive runs, one per row. A new viewer (a layout opened again) starts clean.</summary>
    private readonly ConditionalWeakTable<BoxViewer<SquadContent>, ReviveRun[]> _runs = new();

    public SquadChannel(BasePlugin plugin, SquadLayout layout) : base(plugin, layout, [Key])
    {
        _layout = layout;
    }

    protected override string BoxId(string key) => "sq_list";

    protected override void Paint(CCSPlayerController player, BoxViewer<SquadContent> viewer, Box<SquadContent> box,
                                  SquadContent content)
    {
        ClientState client = viewer.Client;
        ReviveRun[] runs = Runs(viewer);

        for (int i = 0; i < _layout.Rows; i++)
        {
            string id = $"sq_{i}";
            if (i >= content.Members.Count)
            {
                StopRevive(player, viewer, runs[i], id);
                client.Class(player, id, "hidden", true);
                continue;
            }

            SquadMember member = content.Members[i];
            int health = Math.Clamp(member.Health, 0, 100);
            int armor = Math.Clamp(member.Armor, 0, 100);

            client.Text(player, $"{id}_name", member.Name.Trim());
            client.Text(player, $"{id}_armor", armor > 0 ? armor.ToString() : string.Empty);
            client.Group(player, id, "style", Names.StyleClass(member.Color) ?? $"style-{SquadColors.Default[i % SquadColors.Default.Count]}");
            client.Group(player, id, "st", StateClass(member.State));
            client.Group(player, id, "hp", health > 50 ? "hp-hi" : health > 25 ? "hp-mid" : "hp-lo");
            client.Class(player, id, "self", member.Self);
            client.Class(player, id, "helmet", member.Helmet);
            client.Class(player, id, "no-armor", armor == 0);
            client.Group(player, $"{id}_hp", "step", $"step-{(int)Math.Round(health * Steps / 100f)}");

            if (member is { State: SquadState.Reviving, ReviveSeconds: > 0f })
            {
                StartRevive(player, viewer, runs[i], id, member.ReviveSeconds);
            }
            else
            {
                StopRevive(player, viewer, runs[i], id);
            }

            client.Class(player, id, "hidden", false);
        }

        client.ExtraTexts(player, "sq", content.Extras.Texts);
        client.Group(player, box.Id, "at", content.Placement.Class());
        client.Group(player, box.Id, "radar", content.RadarSize.RadarClass());
        client.Group(player, box.Id, "size", content.Size.Class());
        client.Group(player, box.Id, "style", Names.StyleOrNeutral(content.Extras.Style));
        client.FreeClasses(player, box.Id, content.Extras.Classes);
    }

    /// <summary>The list is gone: the layout closes, and its revives with it.</summary>
    protected override void Unpaint(CCSPlayerController player, BoxViewer<SquadContent> viewer, Box<SquadContent> box)
    {
        foreach (ReviveRun run in Runs(viewer))
        {
            run.Active = false;
            run.Generation++;
        }
    }

    private static string StateClass(SquadState state) => state switch
    {
        SquadState.Down => "st-down",
        SquadState.Reviving => "st-revive",
        SquadState.Dead => "st-dead",
        _ => "st-alive",
    };

    private ReviveRun[] Runs(BoxViewer<SquadContent> viewer) =>
        _runs.GetValue(viewer, _ => Enumerable.Range(0, _layout.Rows).Select(_ => new ReviveRun()).ToArray());

    /// <summary>The duration now (or once the last reset has had time to land), <c>run</c> one update later.</summary>
    private void StartRevive(CCSPlayerController player, BoxViewer<SquadContent> viewer, ReviveRun run, string id, float seconds)
    {
        if (run.Active)
        {
            return;
        }

        run.Active = true;
        int generation = ++run.Generation;
        string fill = $"{id}_rev";
        string duration = $"dur-{_layout.Durations.MinBy(d => Math.Abs(d - seconds))}";

        void Start()
        {
            if (!IsCurrent(player, viewer) || run.Generation != generation)
            {
                return;
            }

            viewer.Client.Group(player, fill, "dur", duration);
            After(viewer, RunGapSeconds, () =>
            {
                if (IsCurrent(player, viewer) && run.Generation == generation)
                {
                    viewer.Client.Class(player, fill, "run", true);
                }
            });
        }

        float wait = run.StoppedAt + RestartSeconds - Server.CurrentTime;
        if (wait <= 0f)
        {
            Start();
            return;
        }

        After(viewer, wait, Start);
    }

    /// <summary>Duration and run dropped together, so the fill snaps back instead of sliding.</summary>
    private void StopRevive(CCSPlayerController player, BoxViewer<SquadContent> viewer, ReviveRun run, string id)
    {
        if (!run.Active)
        {
            return;
        }

        run.Active = false;
        run.Generation++;
        run.StoppedAt = Server.CurrentTime;
        viewer.Client.Group(player, $"{id}_rev", "dur", null);
        viewer.Client.Class(player, $"{id}_rev", "run", false);
    }

    private sealed class ReviveRun
    {
        public bool Active;
        public int Generation;
        public float StoppedAt = float.MinValue;
    }
}
