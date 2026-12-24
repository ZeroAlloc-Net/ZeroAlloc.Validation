using System;
using Microsoft.CodeAnalysis;
using Xunit;

namespace ZeroAlloc.Validation.Tests.Generator;

public class DefaultValidatorGeneratorTests
{
    [Fact]
    public void OptIn_EmitsConcreteReadOnlyDefault()
    {
        var (result, output) = GeneratorTestHelper.RunGeneratorAndUpdateCompilation("""
            using ZeroAlloc.Validation;
            namespace Models;
            [Validate(GenerateDefault = true)]
            public class Order { [NotEmpty] public string Name { get; set; } = ""; }
            """);

        var source = GeneratorTestHelper.GetGeneratedSource(result, "Models.OrderValidator.g.cs");
        Assert.Contains("public static OrderValidator Default => field ??= new();", source, StringComparison.Ordinal);
        Assert.Empty(result.Diagnostics);
        Assert.DoesNotContain(output.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void OptIn_IsFoundBesideOtherAttributesAndOptions()
    {
        var (result, output) = GeneratorTestHelper.RunGeneratorAndUpdateCompilation("""
            using ZeroAlloc.Validation;
            namespace Models;
            [System.Serializable]
            [Validate(StopOnFirstFailure = true, GenerateDefault = true)]
            public class Order { [NotEmpty] public string Name { get; set; } = ""; }
            """);

        var source = GeneratorTestHelper.GetGeneratedSource(result, "Models.OrderValidator.g.cs");
        Assert.Contains("public static OrderValidator Default => field ??= new();", source, StringComparison.Ordinal);
        Assert.Empty(result.Diagnostics);
        Assert.DoesNotContain(output.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
    }

    [Theory]
    [InlineData("Validate")]
    [InlineData("Validate(StopOnFirstFailure = true)")]
    [InlineData("Validate(GenerateDefault = false)")]
    public void WithoutOptIn_LeavesPartialValidatorAlone(string attribute)
    {
        var (result, output) = GeneratorTestHelper.RunGeneratorAndUpdateCompilation($$"""
            using ZeroAlloc.Validation;
            namespace Models;
            [{{attribute}}]
            public class Order { [NotEmpty] public string Name { get; set; } = ""; }
            public partial class OrderValidator { public static OrderValidator Default { get; } = new(); }
            """);

        var source = GeneratorTestHelper.GetGeneratedSource(result, "Models.OrderValidator.g.cs");
        Assert.DoesNotContain(" Default", source, StringComparison.Ordinal);
        Assert.Empty(result.Diagnostics);
        Assert.DoesNotContain(output.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void ComposedValidator_ReportsOptInAndKeepsConstructor()
    {
        var (result, output) = GeneratorTestHelper.RunGeneratorAndUpdateCompilation("""
            using ZeroAlloc.Validation;
            namespace Models;
            [Validate] public class Line { [NotEmpty] public string Name { get; set; } = ""; }
            [Validate(GenerateDefault = true)]
            public class Order { public Line Item { get; set; } = new(); }
            """);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("ZV0042", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal("Validate(GenerateDefault = true)", diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan));
        var source = GeneratorTestHelper.GetGeneratedSource(result, "Models.OrderValidator.g.cs");
        Assert.DoesNotContain(" Default", source, StringComparison.Ordinal);
        Assert.Contains("public OrderValidator(", source, StringComparison.Ordinal);
        Assert.DoesNotContain(output.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void DefaultTypeParameter_ClashesOnlyWithOptIn()
    {
        var (result, output) = GeneratorTestHelper.RunGeneratorAndUpdateCompilation("""
            using ZeroAlloc.Validation;
            namespace Models;
            [Validate] public class Box<Default> { [NotEmpty] public string Name { get; set; } = ""; }
            public class Outer<Default>
            {
                [Validate(GenerateDefault = true)]
                public class Item { [NotEmpty] public string Name { get; set; } = ""; }
            }
            """);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("ZV0029", diagnostic.Id);
        Assert.Contains("Outer", diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain(output.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);
    }
}
