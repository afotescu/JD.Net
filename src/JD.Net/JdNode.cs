using System.Buffers;
using System.Collections.Immutable;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace JD.Net;

public readonly record struct JdNull;

public readonly record struct JdVoid;

public sealed record JdArray(ImmutableArray<JdNode> Items)
{
    public bool Equals(JdArray? other)
    {
        if (other is null)
        {
            return false;
        }

        return Items.SequenceEqual(other.Items);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();

        foreach (var item in Items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}

public sealed record JdObject(ImmutableDictionary<string, JdNode> Props)
{
    public bool Equals(JdObject? other)
    {
        if (other is null)
        {
            return false;
        }

        if (other.Props.Count != Props.Count)
        {
            return false;
        }

        foreach (var (key, value) in Props)
        {
            if (!other.Props.TryGetValue(key, out JdNode prop))
            {
                return false;
            }

            if (!prop.Equals(value))
            {
                return false;
            }
        }

        return true;
    }

    public override int GetHashCode()
    {
        var hash = 0;
        foreach (var (key, value) in Props)
        {
            hash ^= HashCode.Combine(key, value);
        }

        return hash;
    }
}

public union JdNode(JdNull, JdVoid, JdArray, JdObject, string, double, bool) : IEquatable<JdNode>
{
    public static JdNode Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new JdVoid();
        }

        using var doc = JsonDocument.Parse(json);

        return FromElement(doc.RootElement);
    }

    public string ToJson()
    {
        if (this is JdVoid)
        {
            return string.Empty;
        }

        var buffer = new ArrayBufferWriter<byte>();

        using var writer = new Utf8JsonWriter(buffer,
            new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

        WriteTo(writer);

        writer.Flush();
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    public JdDiff Diff(JdNode other)
    {
        if (this == other) return JdDiff.Empty;

        var accumulator = ImmutableArray.CreateBuilder<DiffElement>();

        DiffInto(this, other, JdPath.Empty, accumulator);

        return new JdDiff(accumulator.ToImmutable());
    }

    private static void DiffInto(JdNode self, JdNode other, JdPath path,
        ImmutableArray<DiffElement>.Builder accumulator)
    {
        if (self == other) return;

        if ((self, other) is not (JdObject a, JdObject b))
        {
            accumulator.Add(new DiffElement(path, [], self is JdVoid ? [] : [self], other is JdVoid ? [] : [other], []));
            return;
        }

        foreach (var key in a.Props.Keys.Union(b.Props.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            var hasA = a.Props.TryGetValue(key, out var nodeA);
            var hasB = b.Props.TryGetValue(key, out var nodeB);

            var newPath = path.Append(key);

            switch (hasA, hasB)
            {
                case (true, false):
                    accumulator.Add(new DiffElement(newPath, [], [nodeA], [], []));
                    break;
                case (false, true):
                    accumulator.Add(new DiffElement(newPath, [], [], [nodeB], []));
                    break;
                case (true, true):
                    DiffInto(nodeA, nodeB, newPath, accumulator);
                    break;
            }
        }
    }


    private void WriteTo(Utf8JsonWriter writer)
    {
        switch (this)
        {
            case JdObject jdObject:
                writer.WriteStartObject();
                foreach (var (key, value) in jdObject.Props.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(key);
                    value.WriteTo(writer);
                }

                writer.WriteEndObject();
                break;
            case JdArray jdArray:
                writer.WriteStartArray();
                foreach (var item in jdArray.Items)
                {
                    item.WriteTo(writer);
                }

                writer.WriteEndArray();
                break;
            case JdVoid:
                break;
            case JdNull:
                writer.WriteNullValue();
                break;
            case string s:
                writer.WriteStringValue(s);
                break;
            case double d:
                writer.WriteNumberValue(d);
                break;
            case bool b:
                writer.WriteBooleanValue(b);
                break;
        }
    }

    private static JdNode FromElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => ParseObject(element),
            JsonValueKind.Array => ParseArray(element),
            JsonValueKind.Undefined => new JdVoid(),
            JsonValueKind.String => element.GetString() ?? throw new InvalidOperationException(),
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => new JdNull(),
            _ => throw new ArgumentOutOfRangeException(nameof(element), element.ValueKind,
                $"Unsupported {nameof(JsonValueKind)}")
        };
    }

    private static JdArray ParseArray(JsonElement element)
    {
        if (element.ValueKind is not JsonValueKind.Array)
        {
            throw new ArgumentException("Expected an array");
        }

        var builder = ImmutableArray.CreateBuilder<JdNode>(element.GetArrayLength());

        foreach (var item in element.EnumerateArray())
        {
            builder.Add(FromElement(item));
        }

        return new JdArray(builder.MoveToImmutable());
    }


    private static JdObject ParseObject(JsonElement element)
    {
        if (element.ValueKind is not JsonValueKind.Object)
        {
            throw new ArgumentException("Expected an object");
        }

        var builder = ImmutableDictionary.CreateBuilder<string, JdNode>(StringComparer.Ordinal);

        foreach (var prop in element.EnumerateObject())
        {
            builder[prop.Name] = FromElement(prop.Value);
        }

        return new JdObject(builder.ToImmutable());
    }


    public bool Equals(JdNode other)
    {
        return Equals(Value, other.Value);
    }

    public override bool Equals(object? obj)
    {
        return obj is JdNode other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Value?.GetHashCode() ?? 0;
    }

    public static bool operator ==(JdNode left, JdNode right) => left.Equals(right);
    public static bool operator !=(JdNode left, JdNode right) => !left.Equals(right);
}