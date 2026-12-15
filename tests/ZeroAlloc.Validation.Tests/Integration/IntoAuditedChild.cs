using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>A nested model with a synchronous pipeline behavior, <see cref="IntoChildAuditBehavior"/>, issue #438.</summary>
[Validate]
public class IntoAuditedChild
{
    [NotEmpty] public string Code { get; set; } = "";
}
