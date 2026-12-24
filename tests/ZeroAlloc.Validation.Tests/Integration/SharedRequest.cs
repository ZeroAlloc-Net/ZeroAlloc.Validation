namespace ZeroAlloc.Validation.Tests.Integration;

[Validate(GenerateDefault = true)]
public sealed class SharedRequest<T> where T : class
{
    [NotEmpty] public string Name { get; set; } = "";
}
