using System.Threading.Tasks;
using Xunit;

namespace ZeroAlloc.Validation.Tests.Integration;

public class DefaultValidatorTests
{
    [Fact]
    public async Task Default_IsLazyAndSharedPerClosedType()
    {
        var manual = new SharedRequestValidator<string>();
        Assert.Equal(1, SharedRequestValidator<string>.Constructions);

        var validator = SharedRequestValidator<string>.Default;
        Assert.Same(validator, SharedRequestValidator<string>.Default);
        Assert.NotSame(manual, validator);
        Assert.Equal(2, SharedRequestValidator<string>.Constructions);
        Assert.Equal(0, SharedRequestValidator<object>.Constructions);
        Assert.False(validator.Validate(new SharedRequest<string>()).IsValid);
        Assert.True((await validator.ValidateAsync(new SharedRequest<string> { Name = "ok" })).IsValid);
    }
}
