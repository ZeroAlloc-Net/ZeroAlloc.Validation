using System.Collections.Generic;
using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>
/// Three levels, a nested member and a collection whose items nest again, so a failure path
/// needs the whole chain: <c>Lines[2].Address.City</c>, issue #438.
/// </summary>
[Validate]
public class IntoOrder
{
    [NotEmpty] public string Customer { get; set; } = "";
    public IntoAddress? Shipping { get; set; }
#pragma warning disable MA0016 // deliberately concrete: List<T> takes the span iteration, the common case
    public List<IntoLine>? Lines { get; set; }
#pragma warning restore MA0016
}
