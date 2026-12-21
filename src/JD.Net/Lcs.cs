using System.Collections.Immutable;

namespace JD.Net;

internal readonly record struct IndexPair(int Left, int Right);

internal static class Lcs
{
    public static ImmutableArray<IndexPair> ComputeIndexPairs(
        ImmutableArray<JdNode> left,
        ImmutableArray<JdNode> right)
    {
        var table = new int[left.Length + 1, right.Length + 1];

        for (var i = 1; i <= left.Length; i++)
        {
            for (var j = 1; j <= right.Length; j++)
            {
                if (left[i - 1] == right[j - 1])
                {
                    table[i, j] = table[i - 1, j - 1] + 1;
                }
                else
                {
                    table[i, j] = Math.Max(table[i - 1, j], table[i, j - 1]);
                }
            }
        }

        var l = left.Length;
        var r = right.Length;

        var pairs = new IndexPair[table[left.Length, right.Length]];

        while (l > 0 && r > 0)
        {
            if (left[l - 1] == right[r - 1])
            {
                pairs[table[l, r] - 1] = new IndexPair(l - 1, r - 1);
                l--;
                r--;
            }
            else if (table[l - 1, r] >= table[l, r - 1])
            {
                l--;
            }
            else
            {
                r--;
            }
        }

        return [.. pairs];
    }
}