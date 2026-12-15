# Nested validators write into the parent's failure buffer (#438)

## Intent

A nested or collection child validator today builds its own `FailureBuffer`, ends in
`ToResult()`, and the parent copies every failure into its own buffer under a prefixed path.
For an `Order` with an `Address` and five `OrderLine`s that happens six times per `Validate`,
and costs about 58% over hand-written code where a shared buffer costs about 16%, as the issue
measured. Iodine.Validation benchmarks against ZA on exactly this shape.

Goal: the synchronous nested path writes into one buffer, the valid path stays at 0 B, and the
invalid path allocates less, because the per-child result arrays go away.

Non-goals: the async path (a `ref` buffer cannot cross an `await`), any change to the failures
reported or their order, any breaking API change.

## Approaches

1. **Parent prefixes after the call (chosen).** `ValidateInto(T instance, ref FailureBuffer
   buffer)` takes no path. The child adds failures under its own property names; the parent
   records `buffer.Count` before the call and, only when the count grew, rewrites those entries
   with `FailureBuffer.PrefixFrom(start, name)` or `PrefixFrom(start, name, index)`. The valid
   path costs one integer compare per child. A failure allocates one string per nesting level,
   as today, and no arrays.
2. **Lazily joined path chain**, a `ref struct` holding its parent, as the issue suggested.
   Rejected: a ref field to a ref struct does not compile, CS9050, checked on SDK 11 with
   `LangVersion=preview`.
3. **Fixed-depth segment struct** passed by `in`, one string per failure. Rejected: every nested
   call copies the segment array on the valid path, and depth is capped.
4. **String prefix parameter**, the investigation prototype. Rejected: a grandchild needs the
   parent to concatenate its prefix before every call, which allocates on the valid path.

## Decided

- `ValidatorFor<T>` gains `public virtual void ValidateInto(T instance, ref FailureBuffer buffer)`,
  `[EditorBrowsable(EditorBrowsableState.Never)]`. The default calls `Validate` and adds each
  failure unchanged, so hand-written, `[ValidateWith]` and third-party validators keep working.
- `FailureBuffer` gains `PrefixFrom(int start, string propertyName)` writing `name.` + path, and
  `PrefixFrom(int start, string propertyName, int index)` writing `name[index].` + path, index
  formatted invariantly. Same strings as today's merge.
- Generated synchronous validators override `ValidateInto` with a second emission of the same
  rule body. `Validate` keeps its current body unchanged, including fail-fast's direct
  single-failure return, so top-level and flat numbers cannot regress. Cost: larger generated
  code.
- Generated parents call `child.ValidateInto(item, ref _buf)` for nested members and collection
  items in the synchronous body, then `PrefixFrom` when the count grew.
- Inside `ValidateInto`, every `return <result>` of the body becomes a plain `return`: the
  `[SkipWhen]` early return, model-level fail-fast's group returns, and the direct single-failure
  return, which adds to the buffer instead. Fail-fast compares against counts taken inside the
  call, so the parent's earlier failures do not trigger it.
- Not overridden, so they inherit the default merge: a validator with synchronous pipeline
  behaviors, so its behaviors still run when nested, and a validator that requires async, whose
  `Validate` throws as before.
- Async bodies keep `ValidateAsync` plus `AsyncFailureBuffer.AddNested`.
- The Options and AspNetCore generators call only the top-level `Validate`/`ValidateAsync`; no
  code change, tests confirm the same failures and order for a nested model.
- Release: `feat:`, minor. New public API goes in `PublicAPI.Unshipped.txt`.
- A nested benchmark in `benchmarks/` on the issue's Order shape, valid and invalid, and exact
  allocation gates on the nested valid and invalid paths. Existing nested failure budgets drop
  and are re-asserted exactly. `docs/performance.md` and README are re-measured.

## Left to the builder

Snapshot updates, the exact emitter refactor that produces the two bodies, test model names.
