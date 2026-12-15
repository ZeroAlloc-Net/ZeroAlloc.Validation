# ZeroAlloc.Validation Benchmarks

Compares **ZeroAlloc.Validation** against **FluentValidation** across three model shapes, the precision and enum rules, and both the valid and invalid execution paths, and a nested order graph against the same rules written by hand.

## Environment

Measured 2026-12-15 against **FluentValidation 12.2.0**, the version the benchmark project
references, out of process in three launches per benchmark, pinned to two cores with `taskset`, on
a KVM virtual machine on a shared host that other workloads were using at the same time:

```
BenchmarkDotNet v0.15.8, Linux Debian GNU/Linux 13 (trixie)
Intel Core Ultra 7 255H 3.69GHz, 1 CPU, 12 logical and 12 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3
```

> Allocations are exact. Speed is shown as same-run ratios, because the benchmark host is a shared VM; absolute timings are not published.

Each table comes from one BenchmarkDotNet run in which ZeroAlloc.Validation and FluentValidation
were measured side by side. `Ratio` is each row's mean time relative to `FV_Valid` in that run, and
the speedups are FluentValidation's mean divided by ZeroAlloc's from the same run, with the lowest
and highest of the three launches in brackets.

## Running the benchmarks

```bash
# From repo root
dotnet build benchmarks/ZeroAlloc.Validation.Benchmarks -c Release --no-incremental
cd benchmarks/ZeroAlloc.Validation.Benchmarks
taskset -c 8,9 dotnet run -c Release -- --filter '*' --launchCount 3
```

> `--no-incremental` is required because the source generator's output assembly is excluded from
> MSBuild's incremental-build inputs (`ReferenceOutputAssembly="false"`). Without it, a change to
> the generator is not detected and stale generated code may be benchmarked.

---

## Benchmark 1 — Flat model

Three directly validated properties: `[NotEmpty][MaxLength(50)]`, `[GreaterThan(0)]`,
`[NotEmpty][EmailAddress]`. No nesting or collections.

```csharp
[Validate]
public class BenchOrder
{
    [NotEmpty][MaxLength(50)] public string  Reference { get; set; } = "";
    [GreaterThan(0)]          public decimal Amount    { get; set; }
    [NotEmpty][EmailAddress]  public string  Email     { get; set; } = "";
}
```

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   |  0.04 |         - |        0.00 |
| ZA_Invalid |  0.18 |     120 B |        0.17 |
| FV_Valid   |  1.00 |     696 B |        1.00 |
| FV_Invalid | 11.05 |    5216 B |        7.49 |

**Valid path:** ZeroAlloc is **24.5× faster** (23.7–25.1) and allocates **0 bytes** (vs 696 B).
**Invalid path:** ZeroAlloc is **62.5× faster** (61.2–64.8) and allocates **43.5× less** (120 B vs 5,216 B).

---

## Benchmark 2 — Nested model

One scalar property plus a required nested object, each with their own rules.

```csharp
[Validate]
public class BenchOrderNested
{
    [NotEmpty] public string        Reference       { get; set; } = "";
    [NotNull]  public BenchAddress? ShippingAddress { get; set; }
}

[Validate]
public class BenchAddress
{
    [NotEmpty] public string Street     { get; set; } = "";
    [NotEmpty] public string City       { get; set; } = "";
    [NotEmpty] public string PostalCode { get; set; } = "";
}
```

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   | 0.008 |         - |        0.00 |
| ZA_Invalid | 0.160 |     368 B |        0.25 |
| FV_Valid   | 1.000 |    1488 B |        1.00 |
| FV_Invalid | 5.388 |    6032 B |        4.05 |

**Valid path:** ZeroAlloc is **128.0× faster** (107.5–144.9) and allocates **0 bytes** (vs 1,488 B).
**Invalid path:** ZeroAlloc is **33.7× faster** (32.7–34.2) and allocates **16.4× less** (368 B vs 6,032 B).


---

## Benchmark 3 — Collection model

A cart with a string ID and a list of three line items, each validated individually.

```csharp
[Validate]
public class BenchCart
{
    [NotEmpty] public string              CartId { get; set; } = "";
               public List<BenchLineItem> Items  { get; set; } = [];
}

[Validate]
public class BenchLineItem
{
    [NotEmpty]     public string Sku      { get; set; } = "";
    [GreaterThan(0)] public int  Quantity { get; set; }
}
```

_(3 items in both the valid and invalid fixture)_

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   | 0.005 |         - |        0.00 |
| ZA_Invalid | 0.135 |     392 B |        0.11 |
| FV_Valid   | 1.000 |    3528 B |        1.00 |
| FV_Invalid | 3.830 |   11264 B |        3.19 |

**Valid path:** ZeroAlloc is **183.7× faster** (158.6–201.2) and allocates **0 bytes** (vs 3,528 B).
**Invalid path:** ZeroAlloc is **28.4× faster** (28.1–28.7) and allocates **28.7× less** (392 B vs 11,264 B).

---

## Benchmark 4 — Precision and enum rules

`[PrecisionScale]` on a decimal and `[IsInEnum]` on a concrete enum, both of which allocated on the
valid path before issue #316.

```csharp
[Validate]
public class BenchPayment
{
    [PrecisionScale(9, 2)] public decimal            Amount { get; set; }
    [IsInEnum]             public BenchPaymentStatus Status { get; set; }
}
```

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   |  0.02 |         - |        0.00 |
| ZA_Invalid |  0.03 |      88 B |        0.11 |
| FV_Valid   |  1.00 |     816 B |        1.00 |
| FV_Invalid |  3.18 |    6593 B |        8.08 |

**Valid path:** ZeroAlloc is **42.5× faster** (41.9–43.1) and allocates **0 bytes** (vs 816 B).
**Invalid path:** ZeroAlloc is **108.3× faster** (107.4–109.8) and allocates **74.9× less** (88 B vs 6,593 B).

---

## Benchmark 5 — Nested graph against hand-written code

`NestedGraphBenchmark`: an order with a nested address and a list of five lines, issue #438. The
baseline is the same rules written as plain `if`s that only count failures, so `Ratio` is the cost
of the generated validator over the checks themselves. `ZA_Invalid` has one failing line and a
failing address.

| Method              | Ratio | Allocated |
|-------------------- |------:|----------:|
| HandWritten_Valid   |  1.00 |         - |
| HandWritten_Invalid |  1.00 |         - |
| ZA_Valid            |  1.32 |         - |
| ZA_Invalid          |  8.88 |     184 B |

Before nested validators wrote into the parent's failure buffer, `ZA_Valid` measured 1.52 on the
same machine and `ZA_Invalid` allocated 296 B.

---

## Summary

Speedups are FluentValidation's mean divided by ZeroAlloc's, from the same run.

| Scenario | Speedup (valid) | Speedup (invalid) | ZA alloc (valid) | FV alloc (valid) | ZA alloc (invalid) | FV alloc (invalid) |
|---|---:|---:|---:|---:|---:|---:|
| Flat | **24.5×** | 62.5× | **0 B** | 696 B | 120 B | 5,216 B |
| Nested | **128.0×** | 33.7× | **0 B** | 1,488 B | 368 B | 6,032 B |
| Collection (3 items) | **183.7×** | 28.4× | **0 B** | 3,528 B | 392 B | 11,264 B |
| Precision and enum | **42.5×** | 108.3× | **0 B** | 816 B | 88 B | 6,593 B |
