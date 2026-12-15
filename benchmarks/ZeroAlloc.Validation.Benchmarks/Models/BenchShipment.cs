using System.Collections.Generic;
using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Benchmarks.Models;

// The order graph Iodine.Validation benchmarks against ZeroAlloc.Validation: a nested address and
// five order lines, issue #438.
[Validate]
public class BenchShipment
{
    [NotEmpty] public string Customer { get; set; } = "";
    [EmailAddress] public string? Email { get; set; }
    [InclusiveBetween(0, 10000)] public decimal Total { get; set; }
    [NotNull] public BenchShipAddress? Shipping { get; set; }
    [MinLength(1)] public List<BenchShipLine>? Lines { get; set; }
}
