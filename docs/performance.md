---
id: performance
title: Performance
slug: /docs/performance
description: Zero allocation on the valid path — benchmark results comparing ZeroAlloc.Validation against FluentValidation.
sidebar_position: 9
---

# Performance

## Why zero allocation on the valid path

ZeroAlloc.Validation achieves zero allocation on the valid path through a lazy-allocation pattern driven by the source generator.

With `[Validate(GenerateDefault = true)]`, the getter creates a validator on first access
and caches it per closed type. The allocation regression test measures the entire
`AllocFlatModelValidator.Default.Validate(model)` call after that first read and asserts
0 B for a valid model.

At compile time, the generator knows exactly how many rules exist for a given validator. It uses this information to emit a failure buffer with the following behaviour:

- **Valid path:** The buffer is never created. No rule is violated, so no buffer is allocated, and the result returns `Array.Empty<ValidationFailure>()` — a static singleton with no heap cost.
- **Invalid path:** A fixed-size array sized to the total number of rules is allocated exactly once, then trimmed to match the actual number of failures.

Because the generator resolves the rule count statically, there is no need for dynamic sizing or reallocation at runtime.

**Contrast with FluentValidation**, which allocates on every call regardless of whether validation passes:

- An internal `List<ValidationFailure>` is created on every invocation.
- Expression tree delegates are compiled and cached on first use, incurring upfront allocation.
- Value types are boxed when passed through generic pipelines.
- Various dictionary and collection structures are used internally for error accumulation.

These costs are unavoidable in FluentValidation's architecture because it has no compile-time knowledge of rule counts or model shapes.

## Benchmark environment

Measured 2026-12-15 against **FluentValidation 12.2.0**, the version the benchmark project
references, on a shared Linux VM that other workloads were using at the same time, so the
spread between launches is wider than on an idle machine:

```
BenchmarkDotNet v0.15.8, Linux Debian GNU/Linux 13 (trixie)
Intel Core Ultra 7 255H 3.69GHz, 1 CPU, 12 logical and 12 physical cores
.NET SDK 11.0.101
  [Host] : .NET 10.0.14 (10.0.14, 10.0.1426.52326), X64 RyuJIT x86-64-v3
```

> Allocations are exact. Speed is shown as same-run ratios; absolute timings are not published.

Each table comes from one BenchmarkDotNet run in which ZeroAlloc.Validation and FluentValidation
were measured side by side. `Ratio` is each row's mean time relative to `FV_Valid` in that run, and
the speedups are FluentValidation's mean divided by ZeroAlloc's from the same run, with the lowest
and highest of the three launches in brackets. Every benchmark ran out of process in three
launches, pinned to two cores with `taskset`.

## Benchmark results — Flat model

Three directly validated properties: `[NotEmpty][MaxLength(50)]`, `[GreaterThan(0)]`, `[NotEmpty][EmailAddress]`.

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   |  0.04 |         - |        0.00 |
| ZA_Invalid |  0.18 |     120 B |        0.17 |
| FV_Valid   |  1.00 |     696 B |        1.00 |
| FV_Invalid | 11.05 |    5216 B |        7.49 |

**Valid path:** ZeroAlloc is **24.5x faster** (23.7–25.1) and allocates **0 bytes** (vs 696 B).
**Invalid path:** ZeroAlloc is **62.5x faster** (61.2–64.8) and allocates **43.5x less** (120 B vs 5,216 B).

## Benchmark results — Nested model

One scalar property plus a required nested object (3 child properties).

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   | 0.008 |         - |        0.00 |
| ZA_Invalid | 0.160 |     368 B |        0.25 |
| FV_Valid   | 1.000 |    1488 B |        1.00 |
| FV_Invalid | 5.388 |    6032 B |        4.05 |

**Valid path:** ZeroAlloc is **128.0x faster** (107.5–144.9) and allocates **0 bytes** (vs 1,488 B).
**Invalid path:** ZeroAlloc is **33.7x faster** (32.7–34.2) and allocates **16.4x less** (368 B vs 6,032 B).

## Benchmark results — Collection model

A cart with a string ID and a list of three line items.

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   | 0.005 |         - |        0.00 |
| ZA_Invalid | 0.135 |     392 B |        0.11 |
| FV_Valid   | 1.000 |    3528 B |        1.00 |
| FV_Invalid | 3.830 |   11264 B |        3.19 |

**Valid path:** ZeroAlloc is **183.7x faster** (158.6–201.2) and allocates **0 bytes** (vs 3,528 B).
**Invalid path:** ZeroAlloc is **28.4x faster** (28.1–28.7) and allocates **28.7x less** (392 B vs 11,264 B).

## Benchmark results — Nested graph against hand-written code

An order with five validated members, a nested address and a list of five lines, the shape
Iodine.Validation compares against. The baseline is the same rules written as plain `if`s that
only count failures, so `Ratio` is the cost of the generated validator over the checks
themselves. `ZA_Invalid` has one failing line and a failing address.

| Method              | Ratio | Allocated |
|-------------------- |------:|----------:|
| HandWritten_Valid   |  1.00 |         - |
| HandWritten_Invalid |  1.00 |         - |
| ZA_Valid            |  1.32 |         - |
| ZA_Invalid          |  8.88 |     184 B |

Before nested validators wrote into the parent's failure buffer, the same benchmark measured
`ZA_Valid` at 1.52 in a run on the same machine, and `ZA_Invalid` allocated 296 B: each failing
child built its own result array, which the parent then copied.

## Benchmark results — Precision and enum rules

`[PrecisionScale(9, 2)]` on a decimal and `[IsInEnum]` on a concrete enum.

| Method     | Ratio | Allocated | Alloc Ratio |
|----------- |------:|----------:|------------:|
| ZA_Valid   |  0.02 |         - |        0.00 |
| ZA_Invalid |  0.03 |      88 B |        0.11 |
| FV_Valid   |  1.00 |     816 B |        1.00 |
| FV_Invalid |  3.18 |    6593 B |        8.08 |

**Valid path:** ZeroAlloc is **42.5x faster** (41.9–43.1) and allocates **0 bytes** (vs 816 B).
**Invalid path:** ZeroAlloc is **108.3x faster** (107.4–109.8) and allocates **74.9x less** (88 B vs 6,593 B).

## Summary

<!-- BENCH:START -->
_Last refreshed: 2026-12-15, against FluentValidation 12.2.0. Allocations are exact. Speed is shown as same-run ratios; absolute timings are not published. Speedups are FluentValidation's mean divided by ZeroAlloc's, from the same BenchmarkDotNet run._

| Scenario | Speedup (valid) | Speedup (invalid) | ZA alloc (valid) | FV alloc (valid) | ZA alloc (invalid) | FV alloc (invalid) |
|---|---:|---:|---:|---:|---:|---:|
| Flat | **24.5×** | 62.5× | **0 B** | 696 B | 120 B | 5,216 B |
| Nested | **128.0×** | 33.7× | **0 B** | 1,488 B | 368 B | 6,032 B |
| Collection (3 items) | **183.7×** | 28.4× | **0 B** | 3,528 B | 392 B | 11,264 B |
| Precision and enum | **42.5×** | 108.3× | **0 B** | 816 B | 88 B | 6,593 B |

ZeroAlloc.Validation is **24.5–183.7× faster** than FluentValidation 12 on the valid path with **zero heap allocation**. On the invalid path it is 28.4–108.3× faster and allocates 16.4–74.9× less. FluentValidation allocates on every call, valid or not, for its per-call `List<ValidationFailure>` and validation context.
<!-- BENCH:END -->

### Invalid-path figures in the benchmarks

The benchmark models fail more rules, and two of them nest, so they allocate more than the 56–120 B
in the table below. Each figure is exactly the result arrays plus the nested property paths:

- **Flat, 120 B:** one result array holding 3 failures, a 24-byte header plus 3 × 32 bytes.
- **Precision and enum, 88 B:** one result array holding 2 failures.
- **Nested, 368 B:** the parent's 4-failure array, 152 B, and the three path strings
  `ShippingAddress.Street`, `ShippingAddress.City` and `ShippingAddress.PostalCode`, 72, 64 and
  80 B.
- **Collection, 392 B:** the parent's 5-failure array, 184 B, and the four path strings such as
  `Items[0].Sku`, 48, 56, 56 and 48 B.
- **Nested graph, 184 B:** the 2-failure array, 88 B, and the paths `Shipping.City` and
  `Lines[2].Sku`, 48 B each.

A nested or collection child adds its failures straight to the parent's buffer, so no result
array is built per child. Until 3.1 each failing child built its own array, which put the nested
benchmark at 488 B and the collection benchmark at 592 B.

The 304, 608 and 856 B these benchmarks reported before were measured before the failure buffer
moved to `ArrayPool`, when the staging buffer itself was allocated on every failing call.

## Allocation on the invalid path

The valid path never allocates. The invalid path must allocate the result array itself, since a failure has to be handed back somehow, but nothing else needs allocating on the way there.

Failures are staged in a scratch buffer that rents from `ArrayPool<ValidationFailure>.Shared` and only on the first failure, so a validation that reports nothing never touches the pool at all. A failing validation therefore costs the result array and nothing else:

| model shape | valid | invalid |
|---|---:|---:|
| 1 rule, 1 failure | 0 B | 56 B |
| 3 properties, 1 failure | 0 B | 56 B |
| 3 properties, 3 failures | 0 B | 120 B |
| 1 property with 3 rules, 2 failures | 0 B | 88 B |
| inherited rules, 1 failure | 0 B | 56 B |

56 B is a one-element `ValidationFailure[]`: a 24-byte array header plus one 32-byte failure. Everything above it scales with the number of failures actually reported, not with the number of rules declared.

Under `[Validate(StopOnFirstFailure = true)]` there is a further shortcut. A property that can only ever produce one failure (a single rule, or several rules behind `[StopOnFirstFailure]`) returns its result array directly without staging anything, so the buffer is not even created. Where every property in the model is like that, no buffer is emitted at all. See [Model-level short-circuit](./advanced.md#validatestoponfirstfailure--true--model-level-short-circuit).

### Collection property types

How a collection property is declared decides how it is walked, and `foreach` over an interface would box its enumerator on every validation — valid path included. The generator avoids that where the type allows it:

| declared as | walked by | allocates |
|---|---|---:|
| `T[]` | `foreach` (already compiles to indexing) | 0 B |
| `List<T>` | span over the backing array | 0 B |
| `IList<T>` | indexer | 0 B |
| `IReadOnlyList<T>` | indexer | 0 B |
| `IEnumerable<T>` | `foreach` | 32 B |

`IEnumerable<T>` exposes no count and no indexer, so its enumerator is unavoidable. Prefer any of the other four for a collection that is validated on a hot path.

A `[CustomValidation]` method written with `yield return` also allocates its iterator state machine on every call, even when it yields nothing. Declaring it to return `ValidationFailure[]` or `ReadOnlySpan<ValidationFailure>` instead, and handing back an empty one when there is nothing to report, costs 0 B. See [choosing a return type](./custom-validation.md#which-return-type-to-use).

### Pipeline behaviors

A `[PipelineBehavior]` wraps the validation body in a chain of `next` delegates. Every lambda of
the chain is `static`, so the compiler creates each one once and a call through the chain
allocates no delegate, on every model.

The validator itself is the chain's state. Each behavior's `Handle` takes it as its second
argument and passes it on to `next`; a behavior never names the validator's type, it is a plain
`TState`. A model with a nested, collection or `[ValidateWith]` validator reads those validators
through that state instead of through `this`, which a `static` lambda cannot capture. This covers
`Validate`, `ValidateAsync`, and the asynchronous validation of a model with asynchronous rules,
and generic models.

The shape of `Handle` is the same whether or not the model has nested validators:

```csharp
public static ValidationResult Handle<TModel, TState>(
    TModel instance, TState state, Func<TModel, TState, ValidationResult> next)
    => next(instance, state);

public static ValueTask<ValidationResult> Handle<TModel, TState>(
    TModel instance, TState state, CancellationToken ct,
    Func<TModel, TState, CancellationToken, ValueTask<ValidationResult>> next)
    => next(instance, state, ct);
```

Before [#298](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/298) each call on a
model with nested validators allocated one delegate per behavior, 64 B for one behavior on a
64-bit runtime. #298 cached them in fields of the validator, which cost a field, a first-call
race and a second code path; the state removes the cache.

## Running the benchmarks yourself

```bash
# From repo root
dotnet build benchmarks/ZeroAlloc.Validation.Benchmarks -c Release --no-incremental
cd benchmarks/ZeroAlloc.Validation.Benchmarks
dotnet run -c Release -- --filter '*' --launchCount 3
```

Note: `--no-incremental` is required because the source generator's output assembly is excluded from MSBuild's incremental-build inputs. Without it, a change to the generator may not be detected and stale generated code may be benchmarked.
