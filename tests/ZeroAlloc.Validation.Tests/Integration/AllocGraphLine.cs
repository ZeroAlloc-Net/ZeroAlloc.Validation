using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>An order line of <see cref="AllocGraphOrder"/>, issue #438.</summary>
[Validate]
public class AllocGraphLine
{
    [NotEmpty][Length(3, 8)] public string Sku { get; set; } = "";
    [GreaterThan(0)] public int Quantity { get; set; }
}
