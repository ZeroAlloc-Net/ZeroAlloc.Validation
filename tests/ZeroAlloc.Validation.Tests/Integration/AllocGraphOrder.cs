using System.Collections.Generic;
using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>
/// The order graph Iodine.Validation benchmarks against: a nested address and a list of lines,
/// issue #438. Pins the allocations of a realistic nested model, valid and invalid.
/// </summary>
[Validate]
public class AllocGraphOrder
{
    [NotEmpty] public string Customer { get; set; } = "";
    [EmailAddress] public string? Email { get; set; }
    [InclusiveBetween(0, 10000)] public decimal Total { get; set; }
    [NotNull] public AllocGraphAddress? Shipping { get; set; }
#pragma warning disable MA0016 // deliberately concrete: List<T> takes the span iteration, the common case
    [MinLength(1)] public List<AllocGraphLine>? Lines { get; set; }
#pragma warning restore MA0016
}
