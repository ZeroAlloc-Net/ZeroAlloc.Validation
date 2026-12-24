using System.Linq;
using Xunit;

namespace ZeroAlloc.Validation.Tests.Integration;

public class MultipleMatchesTests
{
    private readonly MultipleMatchesModelValidator _validator = new();

    private string[] Messages(string code) =>
        _validator.Validate(new MultipleMatchesModel { Code = code }).Failures.ToArray()
            .Select(f => f.ErrorMessage).ToArray();

    [Fact]
    public void BothPatternsSatisfied_Passes() => Assert.Empty(Messages("az"));

    [Fact]
    public void FirstPatternFails_ReportsItsMessage() =>
        Assert.Equal(new[] { "Code must start with a." }, Messages("xz"));

    [Fact]
    public void SecondPatternFails_ReportsItsMessage() =>
        Assert.Equal(new[] { "Code must end with z." }, Messages("ab"));

    [Fact]
    public void BothPatternsFail_ReportsBoth() =>
        Assert.Equal(new[] { "Code must start with a.", "Code must end with z." }, Messages("b"));
}
