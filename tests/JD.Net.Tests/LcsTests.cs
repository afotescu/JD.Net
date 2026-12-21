using System.Collections.Immutable;

namespace JD.Net.Tests;

public sealed class LcsTests
{
    private static ImmutableArray<JdNode> ParseArray(string json) =>
        JdNode.Parse(json) is JdArray arr
            ? arr.Items
            : throw new InvalidOperationException("Expected JSON array.");

    // Ported directly from v2/lcs_test.go TestLCS
    [Fact]
    public void ComputeIndexPairs_PrefixRemoved()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[1, 2, 3]"), ParseArray("[2, 3]"));

        Assert.Equal<IndexPair>([new IndexPair(1, 0), new IndexPair(2, 1)], pairs);
    }

    [Fact]
    public void ComputeIndexPairs_PrefixAdded()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[2, 3]"), ParseArray("[1, 2, 3]"));

        Assert.Equal<IndexPair>([new IndexPair(0, 1), new IndexPair(1, 2)], pairs);
    }

    [Fact]
    public void ComputeIndexPairs_MiddleInserted()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[2, 3]"), ParseArray("[2, 5, 3]"));

        Assert.Equal<IndexPair>([new IndexPair(0, 0), new IndexPair(1, 2)], pairs);
    }

    [Fact]
    public void ComputeIndexPairs_DuplicateElements_MatchesJdTieBreaking()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[2, 3, 3]"), ParseArray("[2, 5, 3]"));

        Assert.Equal<IndexPair>([new IndexPair(0, 0), new IndexPair(2, 2)], pairs);
    }

    [Fact]
    public void ComputeIndexPairs_ComplexSequence()
    {
        var pairs = Lcs.ComputeIndexPairs(
            ParseArray("[1, 2, 5, 3, 1, 1, 5, 8, 3]"),
            ParseArray("[1, 2, 3, 3, 4, 4, 5, 1, 6]"));

        Assert.Equal<IndexPair>(
            [new IndexPair(0, 0), new IndexPair(1, 1), new IndexPair(2, 6), new IndexPair(4, 7)],
            pairs);
    }

    [Fact]
    public void ComputeIndexPairs_EmptyLeft_ReturnsEmpty()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[]"), ParseArray("[2, 5, 3]"));

        Assert.Empty(pairs);
    }

    [Fact]
    public void ComputeIndexPairs_EmptyRight_ReturnsEmpty()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[3, 4]"), ParseArray("[]"));

        Assert.Empty(pairs);
    }

    [Fact]
    public void ComputeIndexPairs_Strings()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("""["foo"]"""), ParseArray("""["baz", "foo"]"""));

        Assert.Equal<IndexPair>([new IndexPair(0, 1)], pairs);
    }

    [Fact]
    public void ComputeIndexPairs_ClassicDnaSequence()
    {
        var pairs = Lcs.ComputeIndexPairs(
            ParseArray("""["T", "G", "A", "G", "T", "A"]"""),
            ParseArray("""["G", "A", "T", "A"]"""));

        Assert.Equal<IndexPair>(
            [new IndexPair(1, 0), new IndexPair(2, 1), new IndexPair(4, 2), new IndexPair(5, 3)],
            pairs);
    }

    [Fact]
    public void ComputeIndexPairs_IdenticalArrays_MatchesAllIndices()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[1, 2, 3]"), ParseArray("[1, 2, 3]"));

        Assert.Equal<IndexPair>([new IndexPair(0, 0), new IndexPair(1, 1), new IndexPair(2, 2)], pairs);
    }

    [Fact]
    public void ComputeIndexPairs_DisjointArrays_ReturnsEmpty()
    {
        var pairs = Lcs.ComputeIndexPairs(ParseArray("[1, 2]"), ParseArray("[3, 4]"));

        Assert.Empty(pairs);
    }

    [Fact]
    public void ComputeIndexPairs_NestedObjects_UsesStructuralEquality()
    {
        var pairs = Lcs.ComputeIndexPairs(
            ParseArray("""[{"a": 1, "b": 2}, {"x": 9}]"""),
            ParseArray("""[{"y": 0}, {"b": 2, "a": 1.0}]"""));

        Assert.Equal<IndexPair>([new IndexPair(0, 1)], pairs);
    }
}