using System.Collections.Immutable;
using System.Text;

namespace JD.Net;

public sealed record DiffElement(
    JdPath Path,
    ImmutableArray<JdNode> Before,
    ImmutableArray<JdNode> Remove,
    ImmutableArray<JdNode> Add,
    ImmutableArray<JdNode> After)
{
    public string Render()
    {
        var builder = new StringBuilder();

        builder
            .Append("@ ")
            .Append(Path.ToJson())
            .Append('\n');

        foreach (var node in Before)
        {
            if (node is JdVoid)
            {
                builder.Append("[\n");
                continue;
            }

            builder
                .Append("  ")
                .Append(node.ToJson())
                .Append('\n');
        }

        foreach (var node in Remove)
        {
            if (node is JdVoid) continue;

            builder
                .Append("- ")
                .Append(node.ToJson())
                .Append('\n');
        }

        foreach (var node in Add)
        {
            if (node is JdVoid) continue;

            builder
                .Append("+ ")
                .Append(node.ToJson())
                .Append('\n');
        }


        foreach (var node in After)
        {
            if (node is JdVoid)
            {
                builder.Append("]\n");
                continue;
            }

            builder
                .Append("  ")
                .Append(node.ToJson())
                .Append('\n');
        }

        return builder.ToString();
    }

    public bool Equals(DiffElement? other) => other is not null &&
                                              Path.Equals(other.Path) &&
                                              Before.SequenceEqual(other.Before) &&
                                              Remove.SequenceEqual(other.Remove) &&
                                              Add.SequenceEqual(other.Add) &&
                                              After.SequenceEqual(other.After);

    public override int GetHashCode()
    {
        var hash = new HashCode();

        hash.Add(Path);

        hash.Add(Before.Length);
        foreach (var item in Before)
        {
            hash.Add(item);
        }

        hash.Add(Remove.Length);
        foreach (var item in Remove)
        {
            hash.Add(item);
        }

        hash.Add(Add.Length);
        foreach (var item in Add)
        {
            hash.Add(item);
        }

        hash.Add(After.Length);
        foreach (var item in After)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}

public sealed record JdDiff(ImmutableArray<DiffElement> Elements)
{
    public static JdDiff Empty { get; } = new(ImmutableArray<DiffElement>.Empty);

    public bool IsEmpty => Elements.IsEmpty;

    public string Render()
    {
        if (Elements.IsEmpty)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();

        foreach (var element in Elements)
        {
            builder.Append(element.Render());
        }

        return builder.ToString();
    }


    public bool Equals(JdDiff? other)
    {
        if (other is null)
        {
            return false;
        }

        return Elements.SequenceEqual(other.Elements);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();

        foreach (var segment in Elements)
        {
            hash.Add(segment);
        }

        return hash.ToHashCode();
    }
}