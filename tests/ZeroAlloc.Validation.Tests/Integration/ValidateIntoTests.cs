using System;
using System.Linq;
using Xunit;
using ZeroAlloc.Validation.Internal;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>
/// Issue #438: the generated <c>ValidateInto</c> adds to a buffer exactly the failures
/// <c>Validate</c> returns, in the same order, after whatever the buffer already holds. Each
/// test pre-fills the buffer with one failure, as a parent's own failures would, so fail-fast
/// must count only what this call added.
/// </summary>
public class ValidateIntoTests
{
    private static readonly ValidationFailure Existing = new() { PropertyName = "Existing", ErrorMessage = "existing" };

    private static ValidationFailure[] Into<T>(ValidatorFor<T> validator, T model)
    {
        var buf = new FailureBuffer(4);
        buf.Add(Existing);
        validator.ValidateInto(model, ref buf);
        return buf.ToResult().Failures.ToArray();
    }

    private static void AssertMatchesValidate<T>(ValidatorFor<T> validator, T model, int expectedFailures)
    {
        var expected = validator.Validate(model).Failures.ToArray();
        Assert.Equal(expectedFailures, expected.Length);

        var actual = Into(validator, model);

        Assert.Equal(expected.Length + 1, actual.Length);
        Assert.Equal("Existing", actual[0].PropertyName);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].PropertyName, actual[i + 1].PropertyName);
            Assert.Equal(expected[i].ErrorMessage, actual[i + 1].ErrorMessage);
            Assert.Equal(expected[i].ErrorCode, actual[i + 1].ErrorCode);
            Assert.Equal(expected[i].Severity, actual[i + 1].Severity);
        }
    }

    [Fact]
    public void FlatModel_AddsSameFailuresAsValidate() =>
        AssertMatchesValidate(new AllocFlatModelValidator(), new AllocFlatModel { Name = "", Age = 0 }, 2);

    [Fact]
    public void FailFastModel_AddsOnlyFirstFailingGroup() =>
        AssertMatchesValidate(new FailFastMixedModelValidator(), new FailFastMixedModel { PlayerId = "p", Region = "" }, 2);

    [Fact]
    public void FailFastModel_StopsAfterFirstGroup_DespiteExistingFailure() =>
        AssertMatchesValidate(new FailFastMixedModelValidator(), new FailFastMixedModel { PlayerId = "", Region = "" }, 1);

    [Fact]
    public void FailFastDirectReturnModel_AddsSingleFailure() =>
        AssertMatchesValidate(new FailFastSingleModelValidator(), new FailFastSingleModel { PlayerId = "", Score = 0 }, 1);

    [Fact]
    public void FailFastDirectReturnModel_Valid_AddsNothing() =>
        AssertMatchesValidate(new FailFastSingleModelValidator(), new FailFastSingleModel { PlayerId = "p", Score = 1 }, 0);

    [Fact]
    public void SkipWhenModel_Skipped_AddsNothing() =>
        AssertMatchesValidate(new SkipWhenModelValidator(), new SkipWhenModel { Name = "", IsDraft = true }, 0);

    [Fact]
    public void CustomValidationModel_AddsCustomFailure() =>
        AssertMatchesValidate(new CustomValidationModelValidator(), new CustomValidationModel { Reference = "", RequiresPromo = true }, 2);
}
