namespace Maviray.Mapper.Internal;

/// <summary>
/// Identifies a mapping from a source type to a destination type.
/// Used as the key of the <see cref="TypeMap"/> registry.
/// </summary>
internal readonly struct TypePair : IEquatable<TypePair>
{
    public TypePair(Type sourceType, Type destinationType)
    {
        SourceType = sourceType;
        DestinationType = destinationType;
    }

    public Type SourceType { get; }

    public Type DestinationType { get; }

    public bool Equals(TypePair other)
        => SourceType == other.SourceType && DestinationType == other.DestinationType;

    public override bool Equals(object? obj)
        => obj is TypePair other && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(SourceType, DestinationType);

    public override string ToString()
        => $"{SourceType?.Name} -> {DestinationType?.Name}";
}
