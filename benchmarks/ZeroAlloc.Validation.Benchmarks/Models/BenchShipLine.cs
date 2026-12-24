using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Benchmarks.Models;

[Validate]
public class BenchShipLine
{
    [NotEmpty][Length(3, 8)] public string Sku { get; set; } = "";
    [GreaterThan(0)] public int Quantity { get; set; }
}
