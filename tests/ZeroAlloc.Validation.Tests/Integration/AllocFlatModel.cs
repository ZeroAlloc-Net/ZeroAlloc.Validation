using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

[Validate(GenerateDefault = true)]
public class AllocFlatModel
{
    [NotEmpty]
    public string Name { get; set; } = "";

    [GreaterThan(0)]
    public int Age { get; set; }
}
