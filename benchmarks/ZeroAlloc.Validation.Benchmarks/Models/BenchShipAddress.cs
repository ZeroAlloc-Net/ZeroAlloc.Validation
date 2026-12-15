using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Benchmarks.Models;

[Validate]
public class BenchShipAddress
{
    [NotEmpty][MaxLength(50)] public string City { get; set; } = "";
    [Matches("^[0-9]{5}$")] public string? PostCode { get; set; }
}
