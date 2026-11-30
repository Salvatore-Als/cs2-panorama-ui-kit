using PanoramaUiKit.Shared.Common;

namespace PanoramaUiKit.Shared.Loadout;

/// <summary>
/// A loadout layout: a headline and <see cref="Entries"/> entries, each with <see cref="Facts"/> facts, two per line.
/// Contract "loadout" (docs/CONTRACTS.md). Declare it once, reuse the instance.
/// </summary>
public sealed class LoadoutLayout : UiLayout
{
    /// <summary>Exit default matches the bundled stylesheet's slide, plus a margin.</summary>
    public LoadoutLayout()
    {
        ExitSeconds = 0.4f;
    }

    public override string Component => "loadout";

    /// <summary>Entries <c>ld_0</c>..<c>ld_{Entries-1}</c>. Extra entries in <see cref="LoadoutOptions.Entries"/> are dropped.</summary>
    public int Entries { get; init; } = 3;

    /// <summary>Facts per entry. Extra facts in <see cref="LoadoutEntry.Facts"/> are dropped.</summary>
    public int Facts { get; init; } = 8;
}
