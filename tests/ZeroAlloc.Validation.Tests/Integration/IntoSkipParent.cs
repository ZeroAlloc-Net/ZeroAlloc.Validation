using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>
/// A <c>[SkipWhen]</c> child between parent members, issue #438: its early return must end only
/// the child's <c>ValidateInto</c>, not the parent's validation.
/// </summary>
[Validate]
public class IntoSkipParent
{
    public SkipWhenModel? A { get; set; }
    [NotEmpty] public string After { get; set; } = "";
    public SkipWhenModel? B { get; set; }
}
