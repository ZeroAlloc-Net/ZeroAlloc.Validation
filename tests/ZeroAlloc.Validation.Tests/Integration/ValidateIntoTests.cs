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

    private static string[] Names(ValidationResult result) =>
        result.Failures.ToArray().Select(f => f.PropertyName).ToArray();

    [Fact]
    public void ThreeLevelGraph_ReportsFullPathsInDeclarationOrder()
    {
        var validator = new IntoOrderValidator(new IntoAddressValidator(), new IntoLineValidator(new IntoAddressValidator()));
        var model = new IntoOrder
        {
            Customer = "",
            Shipping = new IntoAddress { City = "", PostCode = "1" },
            Lines =
            [
                new IntoLine { Sku = "a", Address = new IntoAddress { City = "c", PostCode = "1" } },
                new IntoLine { Sku = "b" },
                new IntoLine { Sku = "", Address = new IntoAddress { City = "", PostCode = "" } },
            ],
        };

        Assert.Equal(
            new[] { "Customer", "Shipping.City", "Lines[2].Sku", "Lines[2].Address.City", "Lines[2].Address.PostCode" },
            Names(validator.Validate(model)),
            StringComparer.Ordinal);
    }

    [Fact]
    public void ThreeLevelGraph_NestedInBuffer_PrefixesOnlyItsOwnFailures()
    {
        var validator = new IntoOrderValidator(new IntoAddressValidator(), new IntoLineValidator(new IntoAddressValidator()));
        var model = new IntoOrder { Customer = "x", Lines = [new IntoLine { Sku = "", Address = new IntoAddress { City = "c", PostCode = "" } }] };

        var names = Into(validator, model).Select(f => f.PropertyName);

        Assert.Equal(new[] { "Existing", "Lines[0].Sku", "Lines[0].Address.PostCode" }, names, StringComparer.Ordinal);
    }

    [Fact]
    public void FailFastChild_AfterFailingParentRule_StillReportsItsFirstGroup()
    {
        var validator = new IntoFailFastParentValidator(new FailFastMixedModelValidator());
        var model = new IntoFailFastParent { Name = "", Child = new FailFastMixedModel { PlayerId = "", Region = "" } };

        Assert.Equal(new[] { "Name", "Child.PlayerId" }, Names(validator.Validate(model)), StringComparer.Ordinal);
    }

    [Fact]
    public void CustomValidationChild_FailuresArePrefixed()
    {
        var validator = new IntoCustomParentValidator(new CustomValidationModelValidator());
        var model = new IntoCustomParent { Child = new CustomValidationModel { Reference = "", RequiresPromo = true } };

        Assert.Equal(new[] { "Child.Reference", "Child.PromoCode" }, Names(validator.Validate(model)), StringComparer.Ordinal);
    }

    [Fact]
    public void ChildWithSyncBehavior_NestedCall_RunsBehaviorOnce()
    {
        var validator = new IntoAuditedParentValidator(new IntoAuditedChildValidator());
        IntoChildAuditBehavior.Calls = 0;

        var result = validator.Validate(new IntoAuditedParent { Child = new IntoAuditedChild { Code = "" } });

        Assert.Equal(1, IntoChildAuditBehavior.Calls);
        Assert.Equal(new[] { "Child.Code" }, Names(result), StringComparer.Ordinal);
    }

    [Fact]
    public void ValueTypeNestedMembers_BesideAReferenceMember_ReportEachPath()
    {
        var validator = new IntoStructHolderValidator(new IntoPointValidator(), new IntoPointValidator(), new IntoAddressValidator());
        var model = new IntoStructHolder { A = new IntoPoint { X = 0 }, B = new IntoPoint { X = 0 }, C = new IntoAddress { City = "", PostCode = "1" } };

        Assert.Equal(new[] { "A.X", "B.X", "C.City" }, Names(validator.Validate(model)), StringComparer.Ordinal);
    }

    [Fact]
    public void ValueTypeNestedMembers_UnderFailFast_StopAtTheFirstFailingMember()
    {
        var validator = new IntoStructFailFastHolderValidator(new IntoPointValidator(), new IntoPointValidator(), new IntoAddressValidator());
        var model = new IntoStructFailFastHolder { A = new IntoPoint { X = 1 }, B = new IntoPoint { X = 0 }, C = new IntoAddress { City = "" } };

        Assert.Equal(new[] { "B.X" }, Names(validator.Validate(model)), StringComparer.Ordinal);
    }

    [Fact]
    public void SkippingChild_BetweenMembers_DoesNotEndTheParent()
    {
        var validator = new IntoSkipParentValidator(new SkipWhenModelValidator(), new SkipWhenModelValidator());
        var model = new IntoSkipParent
        {
            A = new SkipWhenModel { Name = "", IsDraft = true },
            After = "",
            B = new SkipWhenModel { Name = "" },
        };

        Assert.Equal(new[] { "After", "B.Name" }, Names(validator.Validate(model)), StringComparer.Ordinal);
    }

    [Fact]
    public void ValidateWithValidator_HidingValidateInto_StillRunsItsValidate()
    {
        var result = new IntoHiddenHolderValidator(new IntoHiddenPartValidator()).Validate(new IntoHiddenHolder());

        Assert.False(result.IsValid);
        Assert.Equal("Part.Name", result.Failures[0].PropertyName);
    }
}
