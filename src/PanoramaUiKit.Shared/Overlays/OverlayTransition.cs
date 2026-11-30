namespace PanoramaUiKit.Shared.Overlays;

/// <summary>How an overlay comes on and goes off.</summary>
public enum OverlayTransition
{
    /// <summary>On and off at once.</summary>
    Instant,

    /// <summary>Fades in, and fades out before it goes (class <c>fade</c> on <c>ov_fx</c>, <c>out</c> while leaving).</summary>
    Fade,
}
