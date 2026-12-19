using System.Collections.Immutable;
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

    private static JdNode FromElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Undefined => new JdVoid(),
            JsonValueKind.Object => ParseObject(element),
            JsonValueKind.Array => ParseArray(element),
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
        return (Value != null ? Value.GetHashCode() : 0);
    }
    
    public static bool operator ==(JdNode left, JdNode right) => left.Equals(right);
    public static bool operator !=(JdNode left, JdNode right) => !left.Equals(right);
}