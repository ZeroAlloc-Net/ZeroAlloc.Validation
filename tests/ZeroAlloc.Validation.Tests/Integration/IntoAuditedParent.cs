using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>The parent of <see cref="IntoAuditedChild"/>, which has no behavior of its own.</summary>
[Validate]
public class IntoAuditedParent
{
    public IntoAuditedChild? Child { get; set; }
}
