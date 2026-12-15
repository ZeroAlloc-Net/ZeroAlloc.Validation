using System.Buffers;

namespace ZeroAlloc.Validation.Internal;

public ref struct FailureBuffer
{
    private static readonly ArrayPool<global::ZeroAlloc.Validation.ValidationFailure> Pool =
        ArrayPool<global::ZeroAlloc.Validation.ValidationFailure>.Shared;

    private global::ZeroAlloc.Validation.ValidationFailure[]? _buf;
    private readonly int _capacity;
    private int _count;

    // initialCapacity = totalDirectRules; nested/collection failures may exceed this and trigger Grow().
    // Nothing is rented until the first Add, so a validation that reports no failures never touches
    // the pool at all — the valid path stays free of both allocation and rent/return traffic.
    public FailureBuffer(int initialCapacity)
    {
        _capacity = initialCapacity < 4 ? 4 : initialCapacity;
        _buf = null;
        _count = 0;
    }

    public readonly int Count => _count;

    public void Add(in global::ZeroAlloc.Validation.ValidationFailure f)
    {
        var buf = _buf ??= Pool.Rent(_capacity);
        if (_count == buf.Length)
        {
            Grow();
            buf = _buf!;
        }
        buf[_count++] = f;
    }

    /// <summary>
    /// Prefixes the property name of every failure added since <paramref name="start"/> with
    /// <paramref name="propertyName"/> and a dot, so a nested validator's failures, added under
    /// paths relative to the nested object, read <c>Shipping.City</c>. Generated parents call it
    /// only when the count grew, so the valid path builds no string.
    /// </summary>
    public void PrefixFrom(int start, string propertyName)
    {
        if (start >= _count) return;
        var buf = _buf;
        for (int i = start; i < _count; i++)
        {
            ref var f = ref buf![i];
            f = new global::ZeroAlloc.Validation.ValidationFailure
            {
                PropertyName = string.Concat(propertyName, ".", f.PropertyName),
                ErrorMessage = f.ErrorMessage,
                ErrorCode = f.ErrorCode,
                Severity = f.Severity,
            };
        }
    }

    /// <summary>
    /// Prefixes the property name of every failure added since <paramref name="start"/> with
    /// <paramref name="propertyName"/>, the collection <paramref name="index"/> in brackets and a
    /// dot: <c>Lines[2].Sku</c>. Each path is one concatenation, with no intermediate prefix
    /// string; the runtime caches the text of a small index.
    /// </summary>
    public void PrefixFrom(int start, string propertyName, int index)
    {
        if (start >= _count) return;
        var indexText = index.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        var buf = _buf;
        for (int i = start; i < _count; i++)
        {
            ref var f = ref buf![i];
            f = new global::ZeroAlloc.Validation.ValidationFailure
            {
                PropertyName = string.Concat(propertyName, "[", indexText, "].", f.PropertyName),
                ErrorMessage = f.ErrorMessage,
                ErrorCode = f.ErrorCode,
                Severity = f.Severity,
            };
        }
    }

    private void Grow()
    {
        var current = _buf!;
        var newBuf = Pool.Rent(current.Length * 2);
        System.Array.Copy(current, newBuf, _count);
        Pool.Return(current, clearArray: false); // ValidationFailure is a readonly struct; stale slots pose no GC risk
        _buf = newBuf;
    }

    public global::ZeroAlloc.Validation.ValidationResult ToResult()
    {
        var buf = _buf;
        if (buf is null)
        {
            return new global::ZeroAlloc.Validation.ValidationResult(
                System.Array.Empty<global::ZeroAlloc.Validation.ValidationFailure>());
        }

        if (_count == 0)
        {
            Pool.Return(buf, clearArray: false); // ValidationFailure is a readonly struct; stale slots pose no GC risk
            _buf = null;
            return new global::ZeroAlloc.Validation.ValidationResult(
                System.Array.Empty<global::ZeroAlloc.Validation.ValidationFailure>());
        }

        var result = new global::ZeroAlloc.Validation.ValidationFailure[_count];
        System.Array.Copy(buf, result, _count);
        Pool.Return(buf, clearArray: false); // ValidationFailure is a readonly struct; stale slots pose no GC risk
        _buf = null;
        return new global::ZeroAlloc.Validation.ValidationResult(result);
    }
}
