using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>A parent that fails before its fail-fast child runs, issue #438.</summary>
[Validate]
public class IntoFailFastParent
{
    [NotEmpty] public string Name { get; set; } = "";
    public FailFastMixedModel? Child { get; set; }
}
