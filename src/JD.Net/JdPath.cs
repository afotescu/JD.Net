using System.Buffers;
using System.Collections.Immutable;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace JD.Net;

public union PathSegment(int, string) : IEquatable<PathSegment>
{
    public bool Equals(PathSegment other) => Equals(Value, other.Value);

    public override bool Equals(object? obj) => obj is PathSegment other && Equals(other);

    public override int GetHashCode()
    {
        return Value?.GetHashCode() ?? 0;
    }

    public static bool operator ==(PathSegment left, PathSegment right) => left.Equals(right);

    public static bool operator !=(PathSegment left, PathSegment right) => !left.Equals(right);
}

public sealed record JdPath(ImmutableArray<PathSegment> Segments)
{
    public static JdPath Empty { get; } = new(ImmutableArray<PathSegment>.Empty);

    public static JdPath Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);

        if (doc.RootElement.ValueKind is not JsonValueKind.Array)
        {
            throw new ArgumentException("JSON string must be an array");
        }

        var builder = ImmutableArray.CreateBuilder<PathSegment>(doc.RootElement.GetArrayLength());

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            switch (item.ValueKind)
            {
                case JsonValueKind.String:
                    builder.Add(item.GetString()!);
                    break;
                case JsonValueKind.Number:
                    builder.Add(item.TryGetInt32(out var value)
                        ? value
                        : throw new ArgumentException("cannot convert number to int"));
                    break;
                default:
                    throw new ArgumentException("Array must contain only ints and strings");
            }
        }

        return new JdPath(builder.MoveToImmutable());
    }

    public JdPath Append(PathSegment segment) => new(Segments.Add(segment));

    public string ToJson()
    {
        if (Segments.IsEmpty)
        {
            return "[]";
        }

        var buffer = new ArrayBufferWriter<byte>();

        using var writer = new Utf8JsonWriter(buffer,
            new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

        writer.WriteStartArray();

        foreach (var segment in Segments)
        {
            switch (segment)
            {
                case int i:
                    writer.WriteNumberValue(i);
                    break;
                case string s:
                    writer.WriteStringValue(s);
                    break;
            }
        }

        writer.WriteEndArray();

        writer.Flush();
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    public bool Equals(JdPath? other)
    {
        if (other is null)
        {
            return false;
        }

        return Segments.SequenceEqual(other.Segments);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();

        foreach (var segment in Segments)
        {
            hash.Add(segment);
        }

        return hash.ToHashCode();
    }
}