using ZeroAlloc.Validation.Internal;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>A hand-written validator with a <c>ValidateInto</c> of its own that adds nothing.</summary>
public class IntoHiddenPartValidator : ValidatorFor<IntoHiddenPart>
{
    public override ValidationResult Validate(IntoHiddenPart instance) =>
        new([new ValidationFailure { PropertyName = "Name", ErrorMessage = "always" }]);

    public new void ValidateInto(IntoHiddenPart instance, ref FailureBuffer buffer)
    {
        // Unrelated to the base method, which it hides.
    }
}
