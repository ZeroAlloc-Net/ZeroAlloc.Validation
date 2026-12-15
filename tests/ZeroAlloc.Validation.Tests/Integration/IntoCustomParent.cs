using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>A parent whose child reports a <c>[CustomValidation]</c> failure, issue #438.</summary>
[Validate]
public class IntoCustomParent
{
    public CustomValidationModel? Child { get; set; }
}
