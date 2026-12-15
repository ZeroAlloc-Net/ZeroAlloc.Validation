# Nested ValidateInto Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Nested and collection child validators write into the parent's `FailureBuffer` on the synchronous path, so no per-child result array is built.

**Architecture:** A new virtual `ValidatorFor<T>.ValidateInto(T, ref FailureBuffer)` whose default merges `Validate`. The generator emits an override, a second emission of the rule body in an "into" mode, and generated parents call it, then prefix the new entries with `FailureBuffer.PrefixFrom` only when the count grew.

**Tech Stack:** C#, Roslyn incremental generator (netstandard2.0, Roslyn 5.0.0), xunit, ZeroAlloc.TestHelpers `AllocationGate`, BenchmarkDotNet.

**Spec:** `docs/superpowers/specs/2026-12-15-nested-validate-into-design.md`

## Global Constraints

- Every build/test passes `-p:Version=9.9.9-local.$(git rev-parse --short HEAD)`.
- Run one test project at a time, `-f net10.0` for the inner loop (shared VM). Never the whole solution in parallel.
- Public API changes go in `src/ZeroAlloc.Validation/PublicAPI.Unshipped.txt`; never edit Shipped.
- Allocation budgets are exact; valid paths assert 0 B.
- Generator projects stay on `Microsoft.CodeAnalysis.CSharp` 5.0.0.
- Commits: Conventional Commits, lowercase subject, body lines ≤ 100 chars, no nested parentheses, no Claude trailer or session link.
- Failures and their order must not change for any model.

## Review Focus

1. A child validator with `[Validate(StopOnFirstFailure = true)]` nested in a parent that already has failures: the child must still report its first group, not stop at once. Task 3 pins it.
2. A child with `[SkipWhen]` that skips: no failures, parent continues. Task 2 pins it.
3. A child with sync pipeline behaviors: the behavior still runs once per nested call. Task 2 pins it.
4. `[CustomValidation]` failures in a child come out prefixed exactly as before (`Child.X`). Task 3 pins it.
5. A hand-written `[ValidateWith]` child: default `ValidateInto` path, same paths and order. Task 3 pins it.

---

### Task 1: Runtime API

**Files:**
- Modify: `src/ZeroAlloc.Validation/Internal/FailureBuffer.cs`
- Modify: `src/ZeroAlloc.Validation/Core/ValidatorFor.cs`
- Modify: `src/ZeroAlloc.Validation/PublicAPI.Unshipped.txt`
- Test: `tests/ZeroAlloc.Validation.Tests/FailureBufferTests.cs` (new), `tests/ZeroAlloc.Validation.Tests/ValidateIntoDefaultTests.cs` (new)

**Interfaces:**
- Produces: `public void FailureBuffer.PrefixFrom(int start, string propertyName)` rewrites entries `[start, Count)` to `propertyName + "." + PropertyName`; `public void FailureBuffer.PrefixFrom(int start, string propertyName, int index)` to `propertyName + "[" + index.ToString(CultureInfo.InvariantCulture) + "]." + PropertyName`. Other fields copied unchanged.
- Produces: `[EditorBrowsable(EditorBrowsableState.Never)] public virtual void ValidatorFor<T>.ValidateInto(T instance, ref FailureBuffer buffer)`: calls `Validate(instance)`, adds each failure unchanged.

- [ ] **Step 1: Write failing tests.** `FailureBufferTests`: `PrefixFrom_RewritesOnlyEntriesFromStart` (add "A", record start=1, add "B","C", `PrefixFrom(1,"Child")` → names `A`, `Child.B`, `Child.C`; message, code, severity preserved); `PrefixFrom_WithIndex_FormatsBrackets` (→ `Lines[2].B`); `PrefixFrom_StartEqualsCount_NoOp`. `ValidateIntoDefaultTests`: a hand-written `ValidatorFor<string>` returning two failures; `ValidateInto` on a buffer that already holds one failure → `ToResult()` has 3 failures in order, names unchanged.
- [ ] **Step 2: Run** `dotnet test tests/ZeroAlloc.Validation.Tests -c Release -f net10.0 -p:Version=... --filter "FullyQualifiedName~FailureBufferTests|FullyQualifiedName~ValidateIntoDefaultTests"`. Expected: compile failure, members missing.
- [ ] **Step 3: Implement** both members and add the three lines to `PublicAPI.Unshipped.txt` (the build's RS0016 output gives the exact text). Doc comment on `ValidateInto` says it is infrastructure for generated validators and that overrides must add failures with paths relative to `instance`.
- [ ] **Step 4: Run** the same filter. Expected: PASS.
- [ ] **Step 5: Commit** `feat: add ValidatorFor.ValidateInto and FailureBuffer.PrefixFrom`.

### Task 2: Generated ValidateInto override

**Files:**
- Modify: `src/ZeroAlloc.Validation.Generator/RuleEmitter.cs` (`EmitValidateBody`, `EmitNestedPath`, `EmitNestedPathStop`, `EmitFlatPath`, `EmitFlatPathPropertyRules`, `EmitFlatPathStopOnFirstFailureReturn`)
- Modify: `src/ZeroAlloc.Validation.Generator/ValidatorGenerator.cs` (after `EmitValidateMethod` in `Emit`)
- Test: `tests/ZeroAlloc.Validation.Tests/Generator/ValidateIntoEmissionTests.cs` (new), `tests/ZeroAlloc.Validation.Tests/Integration/ValidateIntoTests.cs` (new) plus models next to it

**Interfaces:**
- Consumes: Task 1 members.
- Produces: `RuleEmitter.EmitValidateBody(..., bool into = false)`; in into mode the body writes to `_buf` declared as `ref var _buf = ref buffer;` instead of `new FailureBuffer(n)`, and every `return <result>` becomes `return;`: `[SkipWhen]`, fail-fast group returns (`if (_buf.Count > _bN) return;`), the direct single-failure return (becomes `_buf.Add(...); return;`), and the final `return _buf.ToResult()` is dropped. The flat path's `needsBuffer == false` case also uses `_buf`.
- Produces: generated `public override void ValidateInto(<Model> instance, ref global::ZeroAlloc.Validation.Internal.FailureBuffer buffer)` with `/// <inheritdoc/>`, emitted only when the model is synchronous (`!RuleEmitter.RequiresAsync`) and `syncBehaviors.Count == 0`.

Note: `GeneratedFields` is shared, so the second emission must not declare fields twice; `CallLineWriter.Emitting` only wraps lines, so check that no diagnostic is reported twice (ZV0032 tests stay green). `MethodCallProbe` keeps compiling the normal body.

- [ ] **Step 1: Write failing generator tests** in `ValidateIntoEmissionTests` (use the helper the other `Generator/*Tests` use to run the generator): `SyncModel_EmitsValidateIntoOverride` (source contains `public override void ValidateInto(`); `ModelWithSyncBehavior_DoesNotOverride`; `AsyncModel_DoesNotOverride`; `FailFastModel_IntoBody_ReturnsVoid` (into body contains `return;`, generated code compiles with no errors).
- [ ] **Step 2: Write failing integration tests** in `ValidateIntoTests`, calling the generated `ValidateInto` directly on a buffer pre-filled with one failure, then `ToResult()`: flat model → its failures follow the pre-filled one, same order and names as `Validate`; `[Validate(StopOnFirstFailure = true)]` model with two failing groups → only the first group added, despite the pre-filled failure; `[SkipWhen]` model that skips → nothing added; fail-fast single-rule model (the direct-return case, reuse `FailFastSingleModel`) → one failure added. Add `ChildWithBehavior_NestedCall_RunsBehaviorOnce` using the existing `NestedSyncAuditBehavior`/`PipelineNestedLine` models if they fit, else a new model plus behavior.
- [ ] **Step 3: Run** `--filter "FullyQualifiedName~ValidateInto"`. Expected: FAIL.
- [ ] **Step 4: Implement** the into mode and the override emission.
- [ ] **Step 5: Run** the filter, then the whole `tests/ZeroAlloc.Validation.Tests` project for net10.0. Expected: PASS. Fix any existing source-string assertion that the extra method breaks.
- [ ] **Step 6: Commit** `feat: generate ValidateInto overrides`.

### Task 3: Parents call ValidateInto

**Files:**
- Modify: `src/ZeroAlloc.Validation.Generator/RuleEmitter.cs` (`EmitNestedValidatorForProp`, `EmitCollectionItemValidation`, sync branches only)
- Modify: existing assertions on `var nestedResult = ...Validate(` / `Validate(_c0Item)` in `Generator/NestedValidatorFieldNameTests.cs`, `GenericValidateModelTests.cs`, `MirroredCallWarningTests.cs:773`, `PipelineBehaviorNestedValidatorTests.cs:198`
- Test: `tests/ZeroAlloc.Validation.Tests/Integration/AllocationRegressionTests.cs`, `Integration/ValidateIntoTests.cs`

**Interfaces:**
- Consumes: Task 1 `PrefixFrom`, Task 2 override.
- Produces: sync parent emission
  ```csharp
  int _n{k} = _buf.Count;               // name unique per call site
  {field}.ValidateInto({access}, ref _buf);
  if (_buf.Count > _n{k}) _buf.PrefixFrom(_n{k}, "{propName}");          // nested
  if (_buf.Count > _n{k}) _buf.PrefixFrom(_n{k}, "{propName}", {idx});   // collection item
  ```
  Same emission in both bodies. The EPS06 pragma around the old copy loop goes away with the loop.

- [ ] **Step 1: Change the gate** `NestedModel_ChildFailure_AllocatesResultArrayOnly` to `Assert.Equal(OneFailureArray + 48, ...)`, comment: the parent's one-failure array plus `"Child.Code"`; the child's array is gone. Add `CollectionModel_ItemFailure_AllocatesResultArrayAndPathOnly` on `AllocCollectionModel` with one failing item, asserting the exact figure measured after Step 4: one array plus the `"Items[i].Code"` string; comment the arithmetic.
- [ ] **Step 2: Add integration tests** to `ValidateIntoTests`: grandchild path `Lines[2].Address.City` (new models `IntoOrder` → `List<IntoLine>` → `IntoAddress`) with failures at every level in the same order as before (assert the full ordered name list); fail-fast child nested after a failing parent rule still reports its first group; `[CustomValidation]` child failure comes out `Child.X`; `[ValidateWith]` hand-written child (reuse `ValidateWithTests` models) keeps paths and order.
- [ ] **Step 3: Run** `--filter "FullyQualifiedName~AllocationRegressionTests|FullyQualifiedName~ValidateInto"`. Expected: the gate fails with 160 against 104.
- [ ] **Step 4: Implement** the parent emission; update the listed source-string assertions to the new calls.
- [ ] **Step 5: Run** each test project in turn, net10.0: `ZeroAlloc.Validation.Tests`, `.Tests.Options`, `.Tests.AspNetCore`, `.Tests.Inject`, `.Tests.NUnit`, `.Tests.MSTest`. Expected: all PASS. Options' `NestedOptionsIntegrationTests` and AspNetCore's `Parcel.Weight` / `Extras[0].Weight` cases confirm unchanged paths there.
- [ ] **Step 6: Commit** `perf: write nested failures into the parent buffer` (body: closes #438).

### Task 4: Nested benchmark and Order-shape gates

**Files:**
- Create: `benchmarks/ZeroAlloc.Validation.Benchmarks/Models/BenchShipment.cs` (`[Validate]` Order shape from the issue: `Customer` `[NotEmpty]`, `Email` `[EmailAddress]`, `Total` `[InclusiveBetween(0, 10000)]`, `Shipping` `[NotNull] BenchShipAddress?`, `Lines` `[MinLength(1)] List<BenchShipLine>?`), `BenchShipAddress.cs` (`City` `[NotEmpty][MaxLength(50)]`, `PostCode` `[Matches("^[0-9]{5}$")]`), `BenchShipLine.cs` (`Sku` `[NotEmpty][Length(3, 8)]`, `Quantity` `[GreaterThan(0)]`). Use whatever attribute names the library actually has for these rules.
- Create: `benchmarks/ZeroAlloc.Validation.Benchmarks/Benchmarks/NestedGraphBenchmark.cs`: `[MemoryDiagnoser]`, a hand-written `if`-based validator as `[Benchmark(Baseline = true)]` for valid, plus `ZA_Valid`, `ZA_Invalid` (one failing line and a failing address), `HandWritten_Invalid`. Five lines per order, built in static fields.
- Modify: `tests/ZeroAlloc.Validation.Tests/Integration/AllocationRegressionTests.cs` + new models `AllocGraphOrder`, `AllocGraphAddress`, `AllocGraphLine` with the same rules.

- [ ] **Step 1: Write gates** `NestedGraph_ValidPath_AllocatesNothing` (`AssertBudget(0, ...)`) and `NestedGraph_InvalidPath_AllocatesExactly` with `Lines[2].Sku` empty: assert the exact figure, commented as one result array plus one path string. Measure on `origin/main` first by running it there in a scratch worktree, and record both numbers in the commit body.
- [ ] **Step 2: Run** the gates. Expected: PASS on this branch with the smaller figure.
- [ ] **Step 3: Add the benchmark**, build with `dotnet build benchmarks/ZeroAlloc.Validation.Benchmarks -c Release --no-incremental`, smoke with `--filter "*NestedGraph*" --job Dry --inProcess`. Expected: runs, ZA rows report 0 B valid. Delete `BenchmarkDotNet.Artifacts`.
- [ ] **Step 4: Commit** `test: nested graph benchmark and allocation gates`.

### Task 5: Measure and document

**Files:**
- Modify: `docs/performance.md` (nested section, the failure-allocation list near line 125), `README.md` (nested row if figures change), `docs/nested-validation.md` (one paragraph on `ValidateInto` for hand-written validators: optional override)

- [ ] **Step 1: Measure** `NestedModelBenchmark` and `NestedGraphBenchmark` on main and on the branch, `taskset -c 2,3 dotnet run ... -- --filter "*Nested*" --launchCount 3 --inProcess`, one run at a time.
- [ ] **Step 2: Update** docs with same-run ratios and exact allocations, labelled with runtime, CPU and spread. Recompute the nested failure-allocation breakdown: no child array.
- [ ] **Step 3: Commit** `docs: nested ValidateInto measurements`.
