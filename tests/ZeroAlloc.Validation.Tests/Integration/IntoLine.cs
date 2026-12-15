using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>A collection item of <see cref="IntoOrder"/> with its own nested model, issue #438.</summary>
[Validate]
public class IntoLine
{
    [NotEmpty] public string Sku { get; set; } = "";
    public IntoAddress? Address { get; set; }
}
