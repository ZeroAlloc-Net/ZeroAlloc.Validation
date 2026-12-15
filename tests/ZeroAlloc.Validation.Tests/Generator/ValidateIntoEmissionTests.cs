using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace ZeroAlloc.Validation.Tests.Generator;

/// <summary>
/// Issue #438: a generated synchronous validator overrides <c>ValidatorFor&lt;T&gt;.ValidateInto</c>
/// so a generated parent can have it write into the parent's failure buffer. A validator with
/// synchronous pipeline behaviors, or one that must validate asynchronously, keeps the default,
/// which calls <c>Validate</c>, so its behaviors still run and its throw is unchanged.
/// </summary>
public class ValidateIntoEmissionTests
{
    private const string Override = "public override void ValidateInto(";

    private static string Generate(string body, out Compilation output)
    {
        var source = $$"""
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using ZeroAlloc.Pipeline;
            using ZeroAlloc.Validation;
            namespace TestModels;

            {{body}}
            """;
        // The trusted platform assemblies include ZeroAlloc.Pipeline, which a behavior needs.
        var trusted = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? "")
            .Split(System.IO.Path.PathSeparator)
            .Where(p => p.Length > 0)
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [CSharpSyntaxTree.ParseText(source)],
            trusted,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var driver = CSharpGeneratorDriver.Create(new ZeroAlloc.Validation.Generator.ValidatorGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out output, out _);
        return GeneratorTestHelper.GetGeneratedSource(driver.GetRunResult(), "TestModels.RequestValidator.g.cs");
    }

    private static string[] Errors(Compilation output) => output.GetDiagnostics()
        .Where(d => d.Severity == DiagnosticSeverity.Error)
        .Select(d => d.ToString())
        .ToArray();

    [Fact]
    public void SyncModel_EmitsValidateIntoOverride()
    {
        var src = Generate("""
            [Validate] public sealed class Request { [NotEmpty] public string? Name { get; init; } }
            """, out var output);

        Assert.Empty(Errors(output));
        Assert.Contains(Override, src, StringComparison.Ordinal);
    }

    [Fact]
    public void ModelWithSyncBehavior_DoesNotOverride()
    {
        var src = Generate("""
            [Validate] public sealed class Request { [NotEmpty] public string? Name { get; init; } }

            [PipelineBehavior(Order = 0, AppliesTo = typeof(Request))]
            public class AuditBehavior : IPipelineBehavior
            {
                public static ZeroAlloc.Validation.ValidationResult Handle<TModel, TState>(
                    TModel instance, TState state, System.Func<TModel, TState, ZeroAlloc.Validation.ValidationResult> next)
                    => next(instance, state);
            }
            """, out var output);

        Assert.Empty(Errors(output));
        Assert.DoesNotContain(Override, src, StringComparison.Ordinal);
    }

    [Fact]
    public void AsyncModel_DoesNotOverride()
    {
        var src = Generate("""
            public sealed class UniqueAttribute : AsyncValidationAttribute<string?>
            {
                public override ValueTask<bool> IsValidAsync(string? value, CancellationToken ct)
                    => new(value != "taken");
            }

            [Validate] public sealed class Request { [Unique] public string? Name { get; init; } }
            """, out var output);

        Assert.Empty(Errors(output));
        Assert.DoesNotContain(Override, src, StringComparison.Ordinal);
    }

    [Fact]
    public void FailFastModel_IntoBody_ReturnsVoid()
    {
        var src = Generate("""
            [Validate(StopOnFirstFailure = true)]
            public sealed class Request
            {
                [NotEmpty] public string? Name { get; init; }
                [NotEmpty][MaxLength(3)] public string? Code { get; init; }
            }
            """, out var output);

        Assert.Empty(Errors(output));
        var into = src[src.IndexOf(Override, StringComparison.Ordinal)..];
        Assert.Contains("return;", into, StringComparison.Ordinal);
        Assert.DoesNotContain("ToResult()", into, StringComparison.Ordinal);
    }
}
