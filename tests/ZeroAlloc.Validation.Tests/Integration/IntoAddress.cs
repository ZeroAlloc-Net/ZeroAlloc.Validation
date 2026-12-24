using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>The innermost model of the <see cref="IntoOrder"/> graph, issue #438.</summary>
[Validate]
public class IntoAddress
{
    [NotEmpty] public string City { get; set; } = "";
    [NotEmpty] public string PostCode { get; set; } = "";
}
