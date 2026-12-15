using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>A value-type nested model, issue #438.</summary>
[Validate]
public readonly struct IntoPoint
{
    [GreaterThan(0)] public int X { get; init; }
}
