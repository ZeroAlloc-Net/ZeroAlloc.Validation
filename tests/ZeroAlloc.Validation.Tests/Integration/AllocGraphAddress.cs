using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>The nested address of <see cref="AllocGraphOrder"/>, issue #438.</summary>
[Validate]
public class AllocGraphAddress
{
    [NotEmpty][MaxLength(50)] public string City { get; set; } = "";
    [Matches("^[0-9]{5}$")] public string? PostCode { get; set; }
}
