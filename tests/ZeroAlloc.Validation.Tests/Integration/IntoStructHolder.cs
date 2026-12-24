using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>
/// Two value-type nested members beside a reference one. A value-type member has no null guard,
/// so before #438 its nested-result local landed at method scope and collided with the next
/// nested member's: CS0128 beside a second value-type member, CS0136 beside a guarded one.
/// </summary>
[Validate]
public class IntoStructHolder
{
    public IntoPoint A { get; set; }
    public IntoPoint B { get; set; }
    public IntoAddress? C { get; set; }
}
