namespace Maviray.Mapper.Internal;

/// <summary>
/// Per-destination-member configuration captured by <c>ForMember</c>. Holds boxed delegates so the
/// configuration model is non-generic and can be compiled uniformly into <see cref="PropertyMap"/>s.
/// </summary>
internal sealed class MemberConfiguration
{
    public MemberConfiguration(string destinationMemberName)
    {
        DestinationMemberName = destinationMemberName;
    }

    public string DestinationMemberName { get; }

    /// <summary>Custom value resolver supplied by <c>MapFrom</c>; <c>null</c> means convention-based.</summary>
    public Func<object, ResolutionContext, object?>? ValueResolver { get; set; }

    /// <summary>Whether the member is excluded from mapping.</summary>
    public bool Ignored { get; set; }

    /// <summary>Optional predicate on the source; when it returns <c>false</c> the member is skipped.</summary>
    public Func<object, bool>? Condition { get; set; }
}
