using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using BenchmarkDotNet.Attributes;
using ZeroAlloc.Validation.Benchmarks.Models;

namespace ZeroAlloc.Validation.Benchmarks.Benchmarks;

// A nested graph: an order with a nested address and five lines, issue #438. The baseline is the
// same rules written as plain ifs that only count failures, so the ratio is the cost of the
// generated validator over the checks themselves. ZA_Invalid has one failing line and a failing
// address.
[MemoryDiagnoser]
[SimpleJob]
public class NestedGraphBenchmark
{
    private static readonly BenchShipmentValidator _za = new(new BenchShipAddressValidator(), new BenchShipLineValidator());
    private static readonly Regex PostCode = new("^[0-9]{5}$", RegexOptions.Compiled);

    private static readonly BenchShipment _valid = Shipment("Utrecht", "SKU-003");
    private static readonly BenchShipment _invalid = Shipment("", "x");

    private static BenchShipment Shipment(string city, string thirdSku) => new()
    {
        Customer = "Ada",
        Email = "ada@example.com",
        Total = 120m,
        Shipping = new BenchShipAddress { City = city, PostCode = "35121" },
        Lines = new List<BenchShipLine>
        {
            new() { Sku = "SKU-001", Quantity = 1 },
            new() { Sku = "SKU-002", Quantity = 2 },
            new() { Sku = thirdSku, Quantity = 3 },
            new() { Sku = "SKU-004", Quantity = 4 },
            new() { Sku = "SKU-005", Quantity = 5 },
        },
    };

    private static int HandWritten(BenchShipment o)
    {
        int failures = 0;
        if (string.IsNullOrEmpty(o.Customer)) failures++;
        if (o.Email is not null && !ZeroAlloc.Validation.Internal.EmailValidator.IsValid(o.Email)) failures++;
        if (o.Total < 0 || o.Total > 10000) failures++;
        if (o.Shipping is null) failures++;
        if (o.Lines is not null && o.Lines.Count < 1) failures++;
        if (o.Shipping is { } a)
        {
            if (string.IsNullOrEmpty(a.City)) failures++;
            if (a.City.Length > 50) failures++;
            if (a.PostCode is not null && !PostCode.IsMatch(a.PostCode)) failures++;
        }
        if (o.Lines is not null)
        {
            foreach (var line in CollectionsMarshal.AsSpan(o.Lines))
            {
                if (string.IsNullOrEmpty(line.Sku)) failures++;
                if (line.Sku.Length is < 3 or > 8) failures++;
                if (line.Quantity <= 0) failures++;
            }
        }
        return failures;
    }

    [Benchmark(Baseline = true)] public bool HandWritten_Valid()   => HandWritten(_valid) == 0;
    [Benchmark]                  public bool HandWritten_Invalid() => HandWritten(_invalid) == 0;
    [Benchmark]                  public bool ZA_Valid()            => _za.Validate(_valid).IsValid;
    [Benchmark]                  public bool ZA_Invalid()          => _za.Validate(_invalid).IsValid;
}
