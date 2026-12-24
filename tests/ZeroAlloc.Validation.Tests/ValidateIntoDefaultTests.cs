using System.Linq;
using Xunit;
using ZeroAlloc.Validation.Internal;

namespace ZeroAlloc.Validation.Tests;

public class ValidateIntoDefaultTests
{
    // A hand-written validator: it does not override ValidateInto, so the base default runs.
    private sealed class TwoFailureValidator : ValidatorFor<string>
    {
        public override ValidationResult Validate(string instance) => new(
        [
            new ValidationFailure { PropertyName = "First", ErrorMessage = "first" },
            new ValidationFailure { PropertyName = "Second", ErrorMessage = "second" },
        ]);
    }

    [Fact]
    public void ValidateInto_Default_AppendsValidateFailuresUnchanged()
    {
        var buf = new FailureBuffer(4);
        buf.Add(new ValidationFailure { PropertyName = "Existing", ErrorMessage = "existing" });

        new TwoFailureValidator().ValidateInto("x", ref buf);

        var failures = buf.ToResult().Failures.ToArray();
        Assert.Equal(new[] { "Existing", "First", "Second" }, failures.Select(f => f.PropertyName), System.StringComparer.Ordinal);
        Assert.Equal("second", failures[2].ErrorMessage);
    }
}
