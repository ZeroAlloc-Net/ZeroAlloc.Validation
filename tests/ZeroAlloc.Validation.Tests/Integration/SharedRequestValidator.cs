namespace ZeroAlloc.Validation.Tests.Integration;

// Observe construction without reading Default.
public partial class SharedRequestValidator<T>
{
    public static int Constructions { get; private set; }

    public SharedRequestValidator() => Constructions++;
}
