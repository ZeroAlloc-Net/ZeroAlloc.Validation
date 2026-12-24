using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

[Validate]
public class MultipleMatchesModel
{
    [Matches("^a", Message = "Code must start with a.")]
    [Matches("z$", Message = "Code must end with z.")]
    public string Code { get; set; } = "";
}
