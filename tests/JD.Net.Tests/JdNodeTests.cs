using System.Collections.Immutable;
using System.Text.Json;

namespace JD.Net.Tests;

public sealed class JdNodeTests
{
    // --- Parsing (ported from v2/node_read_test.go TestUnmarshal + JSON edge cases) ---

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t\r\n")]
    public void Parse_EmptyOrWhitespace_ReturnsVoid(string input)
    {
        var node = JdNode.Parse(input);

        Assert.Equal(new JdNode(new JdVoid()), node);
    }

    [Fact]
    public void Parse_Null_ReturnsJdNull()
    {
        var node = JdNode.Parse("null");

        Assert.Equal(new JdNode(new JdNull()), node);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void Parse_Bool_ReturnsExpectedBool(string input, bool expected)
    {
        var node = JdNode.Parse(input);

        Assert.Equal(new JdNode(expected), node);
    }

    [Theory]
    [InlineData("\"\"", "")]
    [InlineData("\"a\"", "a")]
    [InlineData("\"hello\\nworld\"", "hello\nworld")]
    [InlineData("\"\\u0041\\u2603\"", "A\u2603")]
    public void Parse_String_ReturnsExpectedString(string input, string expected)
    {
        var node = JdNode.Parse(input);

        Assert.Equal(new JdNode(expected), node);
    }

    [Theory]
    [InlineData("0", 0.0)]
    [InlineData("1", 1.0)]
    [InlineData("1.0", 1.0)]
    [InlineData("-42.5", -42.5)]
    [InlineData("1e3", 1000.0)]
    public void Parse_Number_ReturnsExpectedDouble(string input, double expected)
    {
        var node = JdNode.Parse(input);

        Assert.Equal(new JdNode(expected), node);
    }

    [Fact]
    public void Parse_EmptyArray_ReturnsEmptyJdArray()
    {
        var node = JdNode.Parse("[]");

        Assert.Equal(new JdNode(new JdArray(ImmutableArray<JdNode>.Empty)), node);
    }

    [Fact]
    public void Parse_NestedArray_ReturnsExpectedStructure()
    {
        var node = JdNode.Parse("""[1, "two", true, null, [3], {"k": 4}]""");

        var expected = new JdNode(new JdArray(
        [
            1.0,
            "two",
            true,
            new JdNull(),
            new JdArray([3.0]),
            new JdObject(ImmutableDictionary<string, JdNode>.Empty.Add("k", 4.0))
        ]));

        Assert.Equal(expected, node);
    }

    [Fact]
    public void Parse_EmptyObject_ReturnsEmptyJdObject()
    {
        var node = JdNode.Parse("{}");

        Assert.Equal(new JdNode(new JdObject(ImmutableDictionary<string, JdNode>.Empty)), node);
    }

    [Fact]
    public void Parse_DuplicateObjectKeys_LastKeyWins()
    {
        var node = JdNode.Parse("""{"a": 1, "a": 2}""");

        Assert.Equal(JdNode.Parse("""{"a": 2}"""), node);
    }

    [Theory]
    [InlineData("{bad")]
    [InlineData("[1,")]
    [InlineData("undefined")]
    public void Parse_InvalidJson_ThrowsJsonException(string input)
    {
        Assert.ThrowsAny<JsonException>(() => JdNode.Parse(input));
    }

    // --- Structural Equality & Operators ---

    [Theory]
    [InlineData("1", "1.0")]
    [InlineData("true", "true")]
    [InlineData("null", "null")]
    [InlineData("", "   ")]
    [InlineData("[1, 2, [3, 4]]", "[1.0, 2, [3, 4.0]]")]
    [InlineData("""{"a": 1, "b": 2}""", """{"b": 2, "a": 1}""")]
    [InlineData("""{"a": {"x": 1, "y": [true, null]}}""", """{"a": {"y": [true, null], "x": 1.0}}""")]
    public void Equals_EquivalentValues_ReturnsTrue(string jsonA, string jsonB)
    {
        var a = JdNode.Parse(jsonA);
        var b = JdNode.Parse(jsonB);

        Assert.True(a.Equals(b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a, b);
    }

    [Theory]
    [InlineData("null", "")]
    [InlineData("null", "false")]
    [InlineData("true", "false")]
    [InlineData("1", "\"1\"")]
    [InlineData("0", "false")]
    [InlineData("[]", "{}")]
    [InlineData("[1, 2]", "[2, 1]")]
    [InlineData("[1, 2]", "[1, 2, 3]")]
    [InlineData("""{"a": 1}""", """{"A": 1}""")]
    [InlineData("""{"a": 1}""", """{"a": 1, "b": 2}""")]
    [InlineData("""{"a": 1}""", """{"a": 2}""")]
    [InlineData("""{"a": null}""", "{}")]
    public void Equals_DifferentValues_ReturnsFalse(string jsonA, string jsonB)
    {
        var a = JdNode.Parse(jsonA);
        var b = JdNode.Parse(jsonB);

        Assert.False(a.Equals(b));
        Assert.False(a == b);
        Assert.True(a != b);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Equals_NullReference_ReturnsFalseForArrayAndObject()
    {
        var array = new JdArray(ImmutableArray<JdNode>.Empty);
        var obj = new JdObject(ImmutableDictionary<string, JdNode>.Empty);

        Assert.False(array.Equals(null));
        Assert.False(obj.Equals(null));
    }

    // --- GetHashCode & HashSet Contract ---

    [Theory]
    [InlineData("[1, \"a\", [true, null]]", "[1.0, \"a\", [true, null]]")]
    [InlineData("""{"a": 1, "b": 2, "c": [3, 4]}""", """{"c": [3, 4], "b": 2, "a": 1}""")]
    [InlineData("""{"outer": {"x": 1, "y": 2}}""", """{"outer": {"y": 2, "x": 1}}""")]
    public void GetHashCode_EqualNodes_ProduceSameHashCode(string jsonA, string jsonB)
    {
        var a = JdNode.Parse(jsonA);
        var b = JdNode.Parse(jsonB);

        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void HashSet_DeduplicatesAndFindsStructurallyEqualNodes()
    {
        var set = new HashSet<JdNode>
        {
            JdNode.Parse("""{"a": 1, "b": [2, 3]}"""),
            JdNode.Parse("""{"b": [2, 3], "a": 1.0}"""),
            JdNode.Parse("[1, 2]"),
            JdNode.Parse("[1, 2]")
        };

        Assert.Equal(2, set.Count);
        Assert.Contains(JdNode.Parse("""{"b": [2.0, 3], "a": 1}"""), set);
        Assert.DoesNotContain(JdNode.Parse("[2, 1]"), set);
    }

    // --- ToJson & Round-Trip ---

    [Theory]
    [InlineData("", "")]
    [InlineData("   \n\t ", "")]
    [InlineData("null", "null")]
    [InlineData("true", "true")]
    [InlineData("false", "false")]
    [InlineData("\"\"", "\"\"")]
    [InlineData("\"a\"", "\"a\"")]
    [InlineData("\"hello\\nworld\"", "\"hello\\nworld\"")]
    [InlineData("\"<a>&b\"", "\"<a>&b\"")]
    [InlineData("0", "0")]
    [InlineData("1", "1")]
    [InlineData("1.0", "1")]
    [InlineData("-42.5", "-42.5")]
    [InlineData("[]", "[]")]
    [InlineData("[ 1 , \"two\" , true , null ]", "[1,\"two\",true,null]")]
    [InlineData("{}", "{}")]
    [InlineData("""{"b": 2, "a": 1}""", """{"a":1,"b":2}""")]
    [InlineData("""{"z": {"b": 2, "a": 1}, "a": [{"d": 4, "c": 3}]}""", """{"a":[{"c":3,"d":4}],"z":{"a":1,"b":2}}""")]
    [InlineData("""{"a": 1, "a": 2}""", """{"a":2}""")]
    public void ToJson_ProducesCanonicalJson(string input, string expected)
    {
        var actual = JdNode.Parse(input).ToJson();

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("\"hello\\n\\u2603\"")]
    [InlineData("-42.5")]
    [InlineData("""[1, "two", true, null, [3], {"b": 2, "a": 1}]""")]
    [InlineData("""{"outer": {"y": [true, null, 3.5], "x": "ok"}}""")]
    public void ToJson_RoundTrip_ProducesEqualNode(string input)
    {
        var original = JdNode.Parse(input);
        var roundTripped = JdNode.Parse(original.ToJson());

        Assert.Equal(original, roundTripped);
    }
}
