using System.Runtime.InteropServices;

namespace PanoramaUiKit.Internal;

/// <summary>The strip of a randomizer reel: a shuffle of the reel's items with the target on the winner cell.</summary>
internal static class RandomizerDraw
{
    /// <summary>
    /// Item index per cell. Every item comes round once before any comes back, none twice in a row, and the target
    /// is not on the cells next to the winner, so the stop never looks one off. Null when <paramref name="target"/>
    /// is not one of the items.
    /// </summary>
    public static int[]? Strip(int items, int target, int cells, int winnerCell, Random random)
    {
        if (items < 1 || target < 0 || target >= items || winnerCell < 0 || winnerCell >= cells)
        {
            return null;
        }

        int[] strip = new int[cells];
        List<int> bag = [];
        for (int i = 0; i < cells; i++)
        {
            if (i == winnerCell)
            {
                strip[i] = target;
                continue;
            }

            bool besideWinner = Math.Abs(i - winnerCell) == 1;
            int previous = i > 0 ? strip[i - 1] : -1;
            strip[i] = Next(bag, items, random, pick => pick != previous && !(besideWinner && pick == target));
        }

        return strip;
    }

    /// <summary>The next index of a shuffled bag that <paramref name="fits"/>; with too few items, the next one at all.</summary>
    private static int Next(List<int> bag, int items, Random random, Func<int, bool> fits)
    {
        int found = bag.FindIndex(i => fits(i));
        if (found < 0)
        {
            List<int> fresh = Enumerable.Range(0, items).ToList();
            random.Shuffle(CollectionsMarshal.AsSpan(fresh));
            bag.AddRange(fresh);
            found = Math.Max(0, bag.FindIndex(i => fits(i)));
        }

        int pick = bag[found];
        bag.RemoveAt(found);
        return pick;
    }
}
