namespace PanoramaUiKit.Internal;

/// <summary>Headings on a class ladder that covers more than one turn, so a transition never spins the long way.</summary>
internal static class Headings
{
    /// <summary>
    /// <paramref name="heading"/> (0..360) as the turn nearest to <paramref name="previous"/> within
    /// <paramref name="min"/>..<paramref name="max"/>. With none in range, the heading itself: the ladder jumps back once.
    /// </summary>
    public static float Unwrap(float heading, float? previous, float min, float max)
    {
        if (previous is not { } last)
        {
            return heading;
        }

        float best = heading;
        foreach (float candidate in new[] { heading - 360f, heading + 360f })
        {
            if (candidate >= min && candidate <= max && Math.Abs(candidate - last) < Math.Abs(best - last))
            {
                best = candidate;
            }
        }

        return best;
    }
}
