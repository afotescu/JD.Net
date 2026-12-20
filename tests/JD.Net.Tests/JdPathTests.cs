using System.Text.Json;

namespace JD.Net.Tests;

public sealed class JdPathTests
{
    // --- Empty & Append ---

    [Fact]
    public void Empty_HasNoSegmentsAndRendersEmptyArray()
    {
        var path = JdPath.Empty;

        Assert.Empty(path.Segments);
        Assert.Equal("[]", path.ToJson());
    }

    [Fact]
    public void Append_IsImmutableAndBuildsPathInOrder()
    {
        var root = JdPath.Empty;
        var users = root.Append("users");
        var firstUser = users.Append(0);
        var name = firstUser.Append("name");

        Assert.Empty(root.Segments);
        Assert.Single(users.Segments);
        Assert.Equal(2, firstUser.Segments.Length);
        Assert.Equal(3, name.Segments.Length);
        Assert.Equal("""["users",0,"name"]""", name.ToJson());
    }

    // --- ToJson ---

    [Fact]
    public void ToJson_RendersVariousPaths()
    {
        Assert.Equal("[]", JdPath.Empty.ToJson());
        Assert.Equal("""["a"]""", JdPath.Empty.Append("a").ToJson());
        Assert.Equal("[0]", JdPath.Empty.Append(0).ToJson());
        Assert.Equal("[-1]", JdPath.Empty.Append(-1).ToJson());
        Assert.Equal("""["a.b\"c",2]""", JdPath.Empty.Append("a.b\"c").Append(2).ToJson());
    }

    // --- Parse ---

    [Theory]
    [InlineData("[]", "[]")]
    [InlineData("""["a"]""", """["a"]""")]
    [InlineData("[0]", "[0]")]
    [InlineData("[-1]", "[-1]")]
    [InlineData("""[ "users" , 0 , "name" ]""", """["users",0,"name"]""")]
    public void Parse_ValidPaths_RoundTripToCanonicalJson(string input, string expectedJson)
    {
        var path = JdPath.Parse(input);

        Assert.Equal(expectedJson, path.ToJson());
    }

    [Fact]
    public void Parse_ProducesExpectedSegments()
    {
        var path = JdPath.Parse("""["users", 0, "name"]""");
        var expected = JdPath.Empty.Append("users").Append(0).Append("name");

        Assert.Equal(expected, path);
    }

    [Theory]
    [InlineData(""" "not an array" """)]
    [InlineData("{}")]
    [InlineData("123")]
    [InlineData("null")]
    [InlineData("[true]")]
    [InlineData("[null]")]
    [InlineData("[1.5]")]
    public void Parse_InvalidPathStructure_ThrowsArgumentException(string input)
    {
        Assert.Throws<ArgumentException>(() => JdPath.Parse(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[1,")]
    public void Parse_InvalidJson_ThrowsJsonException(string input)
    {
        Assert.ThrowsAny<JsonException>(() => JdPath.Parse(input));
    }

    // --- Equality & GetHashCode ---

    [Fact]
    public void Equals_SameSegments_ReturnsTrue()
    {
        var a = JdPath.Empty.Append("users").Append(0).Append("name");
        var b = JdPath.Empty.Append("users").Append(0).Append("name");

        Assert.True(a.Equals(b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentSegmentsOrOrder_ReturnsFalse()
    {
        var a = JdPath.Empty.Append("users").Append(0);
        var b = JdPath.Empty.Append("users").Append(1);
        var c = JdPath.Empty.Append("users").Append("0");
        var d = JdPath.Empty.Append(0).Append("users");

        Assert.NotEqual(a, b);
        Assert.NotEqual(a, c);
        Assert.NotEqual(a, d);
        Assert.False(a.Equals(null));
    }

    [Fact]
    public void HashSet_DeduplicatesEqualPaths()
    {
        var set = new HashSet<JdPath>
        {
            JdPath.Empty.Append("a").Append(1),
            JdPath.Empty.Append("a").Append(1),
            JdPath.Empty.Append("a").Append(2)
        };

        Assert.Equal(2, set.Count);
        Assert.Contains(JdPath.Empty.Append("a").Append(1), set);
    }
}
