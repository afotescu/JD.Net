using System.Collections.Immutable;

namespace JD.Net.Tests;

public sealed class JdDiffTests
{
    // --- JdDiff.Empty & Render ---

    [Fact]
    public void Empty_HasNoElementsAndRendersEmptyString()
    {
        var diff = JdDiff.Empty;

        Assert.True(diff.IsEmpty);
        Assert.Empty(diff.Elements);
        Assert.Equal("", diff.Render());
    }

    [Fact]
    public void DiffElement_Render_FormatsChangeWithContextAndBoundaryMarkers()
    {
        var element = new DiffElement(
            JdPath.Empty.Append("items").Append(1),
            [new JdVoid(), "apple"],
            ["banana"],
            ["blueberry"],
            ["cherry", new JdVoid()]);

        const string expected =
            "@ [\"items\",1]\n" +
            "[\n" +
            "  \"apple\"\n" +
            "- \"banana\"\n" +
            "+ \"blueberry\"\n" +
            "  \"cherry\"\n" +
            "]\n";

        Assert.Equal(expected, element.Render());
    }

    [Fact]
    public void DiffElement_Render_SkipsVoidInRemoveAndAdd()
    {
        var addOnly = new DiffElement(
            JdPath.Empty.Append("a"),
            ImmutableArray<JdNode>.Empty,
            [new JdVoid()],
            [1.0],
            ImmutableArray<JdNode>.Empty);

        Assert.Equal("@ [\"a\"]\n+ 1\n", addOnly.Render());
    }

    // --- Primitive Diffs ---

    [Theory]
    [InlineData("", "")]
    [InlineData("null", "null")]
    [InlineData("true", "true")]
    [InlineData("false", "false")]
    [InlineData("1", "1")]
    [InlineData("1", "1.0")]
    [InlineData("\"hello\"", "\"hello\"")]
    [InlineData("{}", "{}")]
    [InlineData("""{"a": 1, "b": 2}""", """{"b": 2, "a": 1.0}""")]
    public void Diff_EqualNodes_ReturnsEmptyDiff(string jsonA, string jsonB)
    {
        var diff = JdNode.Parse(jsonA).Diff(JdNode.Parse(jsonB));

        Assert.True(diff.IsEmpty);
        Assert.Equal("", diff.Render());
    }

    [Theory]
    [InlineData("1", "2", "@ []\n- 1\n+ 2\n")]
    [InlineData("true", "false", "@ []\n- true\n+ false\n")]
    [InlineData("\"foo\"", "\"bar\"", "@ []\n- \"foo\"\n+ \"bar\"\n")]
    [InlineData("null", "1", "@ []\n- null\n+ 1\n")]
    [InlineData("1", "\"1\"", "@ []\n- 1\n+ \"1\"\n")]
    [InlineData("{}", "1", "@ []\n- {}\n+ 1\n")]
    [InlineData("[]", "{}", "@ []\n- []\n+ {}\n")]
    public void Diff_DifferentRootValues_RendersRootReplacement(string jsonA, string jsonB, string expected)
    {
        var diff = JdNode.Parse(jsonA).Diff(JdNode.Parse(jsonB));

        Assert.False(diff.IsEmpty);
        Assert.Equal(expected, diff.Render());
    }

    [Theory]
    [InlineData("", "1", "@ []\n+ 1\n")]
    [InlineData("1", "", "@ []\n- 1\n")]
    [InlineData("", "null", "@ []\n+ null\n")]
    [InlineData("null", "", "@ []\n- null\n")]
    public void Diff_VoidAtRoot_RendersAddOrRemoveOnly(string jsonA, string jsonB, string expected)
    {
        var diff = JdNode.Parse(jsonA).Diff(JdNode.Parse(jsonB));

        Assert.Equal(expected, diff.Render());
    }

    // --- Object Diffs ---

    [Fact]
    public void Diff_ObjectPropertyModified_RendersPropertyChange()
    {
        var a = JdNode.Parse("""{"a": 1}""");
        var b = JdNode.Parse("""{"a": 2}""");

        Assert.Equal("@ [\"a\"]\n- 1\n+ 2\n", a.Diff(b).Render());
    }

    [Fact]
    public void Diff_ObjectPropertyAdded_RendersAddition()
    {
        var a = JdNode.Parse("""{"a": 1}""");
        var b = JdNode.Parse("""{"a": 1, "b": 2}""");

        Assert.Equal("@ [\"b\"]\n+ 2\n", a.Diff(b).Render());
    }

    [Fact]
    public void Diff_ObjectPropertyRemoved_RendersRemoval()
    {
        var a = JdNode.Parse("""{"a": 1, "b": 2}""");
        var b = JdNode.Parse("""{"a": 1}""");

        Assert.Equal("@ [\"b\"]\n- 2\n", a.Diff(b).Render());
    }

    [Fact]
    public void Diff_ObjectNullVsMissing_IsNotEqual()
    {
        var a = JdNode.Parse("""{"a": null}""");
        var b = JdNode.Parse("{}");

        Assert.Equal("@ [\"a\"]\n- null\n", a.Diff(b).Render());
        Assert.Equal("@ [\"a\"]\n+ null\n", b.Diff(a).Render());
    }

    [Fact]
    public void Diff_ObjectMultipleChanges_RendersKeysInSortedOrder()
    {
        var a = JdNode.Parse("""{"z": 1, "m": "old", "a": true}""");
        var b = JdNode.Parse("""{"z": 2, "b": 3, "m": "old"}""");

        const string expected =
            "@ [\"a\"]\n" +
            "- true\n" +
            "@ [\"b\"]\n" +
            "+ 3\n" +
            "@ [\"z\"]\n" +
            "- 1\n" +
            "+ 2\n";

        Assert.Equal(expected, a.Diff(b).Render());
    }

    [Fact]
    public void Diff_NestedObjects_RecursesIntoPaths()
    {
        var a = JdNode.Parse("""{"user": {"name": "Alice", "age": 30}}""");
        var b = JdNode.Parse("""{"user": {"name": "Bob", "role": "admin"}}""");

        const string expected =
            "@ [\"user\",\"age\"]\n" +
            "- 30\n" +
            "@ [\"user\",\"name\"]\n" +
            "- \"Alice\"\n" +
            "+ \"Bob\"\n" +
            "@ [\"user\",\"role\"]\n" +
            "+ \"admin\"\n";

        Assert.Equal(expected, a.Diff(b).Render());
    }

    [Fact]
    public void Diff_NestedObjectReplacedByPrimitive_DiffsAtParentPath()
    {
        var a = JdNode.Parse("""{"a": {"b": 1}}""");
        var b = JdNode.Parse("""{"a": 2}""");

        const string expected =
            "@ [\"a\"]\n" +
            "- {\"b\":1}\n" +
            "+ 2\n";

        Assert.Equal(expected, a.Diff(b).Render());
    }

    // --- Equality ---

    [Fact]
    public void Equals_IdenticalDiffs_ReturnsTrue()
    {
        var a = JdNode.Parse("""{"a": 1}""").Diff(JdNode.Parse("""{"a": 2}"""));
        var b = JdNode.Parse("""{"a": 1}""").Diff(JdNode.Parse("""{"a": 2}"""));

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.False(a.Equals(null));
    }
}
