namespace ZeroAlloc.Validation.Tests.Integration;

[Validate]
public class IntoHiddenHolder
{
    [ValidateWith(typeof(IntoHiddenPartValidator))]
    public IntoHiddenPart Part { get; set; } = new();
}
