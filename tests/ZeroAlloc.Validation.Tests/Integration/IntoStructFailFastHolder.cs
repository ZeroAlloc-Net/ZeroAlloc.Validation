using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>As <see cref="IntoStructHolder"/>, under model-level fail-fast.</summary>
[Validate(StopOnFirstFailure = true)]
public class IntoStructFailFastHolder
{
    public IntoPoint A { get; set; }
    public IntoPoint B { get; set; }
    public IntoAddress? C { get; set; }
}
