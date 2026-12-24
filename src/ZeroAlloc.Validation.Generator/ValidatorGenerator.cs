using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using ZeroAlloc.Validation.Generator.Shared;

namespace ZeroAlloc.Validation.Generator;

[Generator]
public sealed class ValidatorGenerator : IIncrementalGenerator
{
    /// <summary>
    /// Opaque wrapper so the IncrementalValueProvider type parameter does not reference
    /// ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo directly, which would force Roslyn
    /// to load that assembly when JIT-compiling <see cref="Initialize"/>. The lists compare by
    /// value, so the step stays unchanged while the behaviors do, issue #209.
    /// </summary>
    private sealed record BehaviorCache(
        EquatableArray<ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> Sync,
        EquatableArray<ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> Async);

    /// <summary>
    /// A <c>[Validate]</c> declaration as the syntax provider finds it: its tree and span, from
    /// which the generation step resolves the model in its own compilation. It holds no symbol, so
    /// it compares equal while the file does not change, issue #209.
    /// </summary>
    private sealed record ValidatorTarget(SyntaxTree Tree, Microsoft.CodeAnalysis.Text.TextSpan Span);

    /// <summary>
    /// One model's generated validator, as the generation step produces it and the output step
    /// adds it: the hint name and source, both <see langword="null"/> when the model gets no
    /// validator, and the diagnostics found. Every part compares by value, so the output step is
    /// cached while generating the model again produces the same result, issue #209.
    /// <paramref name="Walks"/> are the types the validator walks, which the declaring-type step
    /// reports the usages of, issue #290.
    /// </summary>
    internal sealed record GeneratedValidator(
        string? HintName,
        string? Source,
        EquatableArray<DiagnosticInfo> Diagnostics,
        EquatableArray<TypeWalk> Walks);

    /// <summary>Tracking name of the step that generates each validator, so tests can assert that it stays cached.</summary>
    internal const string ValidatorTrackingName = "GeneratedValidator";

    /// <summary>
    /// Tracking name of the step that reports the usages of each declaring type, so tests can
    /// assert that it stays cached.
    /// </summary>
    internal const string DeclaringTypeTrackingName = "DeclaringTypeDiagnostics";

    private const string ValidateAttributeFqn = "ZeroAlloc.Validation.ValidateAttribute";
    private const string ValidateWithFqn      = "ZeroAlloc.Validation.ValidateWithAttribute";
    private const string RuleMessageFqn       = "ZeroAlloc.Validation.RuleMessageAttribute";
    private const string PipelineBehaviorAttributeFqn = "ZeroAlloc.Pipeline.PipelineBehaviorAttribute";

    /// <summary>Tracking name of the ZV0026 step, so tests can assert that it stays cached.</summary>
    internal const string MisplacedRuleMessageTrackingName = "MisplacedRuleMessage";
    private const string TransientFqn = "ZeroAlloc.Inject.TransientAttribute";
    private const string ScopedFqn    = "ZeroAlloc.Inject.ScopedAttribute";
    private const string SingletonFqn = "ZeroAlloc.Inject.SingletonAttribute";

    private static readonly DiagnosticDescriptor ZV0011 = new DiagnosticDescriptor(
        id: "ZV0011",
        title: "Redundant [ValidateWith] attribute",
        messageFormat: "Property '{0}' has [ValidateWith] but its type '{1}' already has [Validate]. Remove [ValidateWith] to use the auto-generated validator.",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0012 = new DiagnosticDescriptor(
        id: "ZV0012",
        title: "Invalid [ValidateWith] validator type",
        messageFormat: "Validator type '{0}' specified via [ValidateWith] on property '{1}' does not implement ValidatorFor<{2}>",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0013 = new DiagnosticDescriptor(
        id: "ZV0013",
        title: "Invalid [CustomValidation] method signature",
        messageFormat: "Method '{0}' decorated with [CustomValidation] must not be generic, must have no parameters and must return IEnumerable<ValidationFailure>, ValidationFailure[] or ReadOnlySpan<ValidationFailure>",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0014 = new DiagnosticDescriptor(
        id: "ZV0014",
        title: "[Validate] on non-readonly struct",
        messageFormat:
            "Struct '{0}' is decorated with [Validate] but is not declared `readonly`. " +
            "A caller can mutate the instance between the validator returning success " +
            "and the consumer reading the value, making validation results stale. " +
            "Declare the struct as `readonly struct` or `readonly record struct`.",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0015 = new DiagnosticDescriptor(
        id: "ZV0015",
        title: "Duplicate pipeline behavior Order",
        messageFormat: "Two behaviors have the same Order value {0} for model '{1}'. '{2}' already uses this Order; each behavior must have a unique Order.",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0035 = new DiagnosticDescriptor(
        id: "ZV0035",
        title: "[PipelineBehavior] type that does not implement IPipelineBehavior",
        messageFormat: "'{0}' has [PipelineBehavior] but does not implement IPipelineBehavior, so it never runs in a validator's pipeline; {1}",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "Only a type that implements ZeroAlloc.Pipeline.IPipelineBehavior joins the pipeline of "
            + "the generated validators. A [PipelineBehavior] type without it is left out, so its "
            + "Handle method is never called. A static class cannot implement an interface; make it "
            + "non-static. It is an error because the behavior the code asks for does not exist.");

    private static readonly DiagnosticDescriptor ZV0017 = new DiagnosticDescriptor(
        id: "ZV0017",
        title: "Validation rules depending on an inaccessible base member are ignored",
        messageFormat: "Base type member '{0}.{1}' is not accessible to the generated validator for '{2}', so the validation rules that depend on it are not enforced. Make the member public or internal, or move it to '{2}'.",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0018 = new DiagnosticDescriptor(
        id: "ZV0018",
        title: "Duplicate validation attribute",
        messageFormat: "Property '{0}' declares [{1}] more than once with the same arguments. The rule is evaluated twice and reports the same failure twice; remove the duplicate.",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0019 = new DiagnosticDescriptor(
        id: "ZV0019",
        title: "Invalid ZeroAllocGeneratedAccessibility value",
        messageFormat: "MSBuild property 'ZeroAllocGeneratedAccessibility' has invalid value '{0}'; allowed values are 'Public' and 'Internal'",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0024 = new DiagnosticDescriptor(
        id: "ZV0024",
        title: "Validation attribute applied where the generator does not read it",
        messageFormat: "'{0}' is applied to '{1}', which the generator does not validate; apply it to a property",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0025 = new DiagnosticDescriptor(
        id: "ZV0025",
        title: "[Validate] type not accessible from the generated validator",
        messageFormat: "The generated validator cannot access '{0}', so no validator is generated for it; make it and every type containing it internal or public",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0026 = new DiagnosticDescriptor(
        id: "ZV0026",
        title: "[RuleMessage] on a class that is not a custom rule",
        messageFormat: "'{0}' has [RuleMessage] but does not derive from ValidationAttribute<T> or AsyncValidationAttribute<T>, so the message is never used",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "[RuleMessage] supplies the default message of a custom rule, an attribute deriving from "
            + "ValidationAttribute<T> or AsyncValidationAttribute<T>. On any other class nothing reads "
            + "it. Derive the class from one of them, or remove the attribute.");

    private static readonly DiagnosticDescriptor ZV0028 = new DiagnosticDescriptor(
        id: "ZV0028",
        title: "Validation method the generated validator cannot call",
        messageFormat: "Method '{0}', used by {1}, cannot be called from the generated validator because it {2}",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "The generated validator is a separate class, so it calls [CustomValidation], [Must], "
            + "When, Unless and [SkipWhen] methods as instance.Method(). A static method, or one that "
            + "is private or protected, cannot be called that way, so the rule is skipped. Make the "
            + "method a public or internal instance method.");

    private static readonly DiagnosticDescriptor ZV0030 = new DiagnosticDescriptor(
        id: "ZV0030",
        title: "Validation method call that does not compile",
        messageFormat: "Method '{0}', used by {1}, cannot be called by the generated validator: {2}",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "The generated validator calls a [Must] predicate as instance.Method(instance.Property), "
            + "and a When, Unless or [SkipWhen] condition as instance.Method(), used as a condition. "
            + "Each call is compiled in the generated file's context before it is emitted; one that "
            + "fails is reported with the compiler's error and left out. The rule is then skipped, or "
            + "for [SkipWhen] the model is always validated.");

    private static readonly DiagnosticDescriptor ZV0032 = new DiagnosticDescriptor(
        id: "ZV0032",
        title: "Validation call that raises a compiler warning in the generated validator",
        messageFormat: "The generated validator's call '{0}', made for {1}, raises {2}: {3}",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "The generated validator calls [Must] predicates, When, Unless and [SkipWhen] methods, "
            + "[CustomValidation] methods and custom rules for you. When the compiler warns on such a "
            + "call, for example CS8604 for a possibly-null argument or CS0612 for an obsolete method, "
            + "the warning is reported here, at the attribute, where it can be fixed or suppressed, "
            + "and the generated call is wrapped in a pragma for exactly that warning. Otherwise it "
            + "would fail a TreatWarningsAsErrors build in a file the user cannot edit. CS0619, the "
            + "use of an [Obsolete(error: true)] member, is an error that pragma cannot suppress, so "
            + "that call is left out of the generated validator and reported here as an error. A "
            + "nested or collection property that is [Obsolete(error: true)] is not validated either, "
            + "and the validator takes no validator for it; that is reported at the property.");

    private static readonly DiagnosticDescriptor ZV0029 = new DiagnosticDescriptor(
        id: "ZV0029",
        title: "[Validate] on a generic type whose type parameters the validator cannot declare",
        messageFormat: "'{0}' declares type parameter '{1}' {2}, so no validator is generated; rename it",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "The validator of a generic model, or of one declared inside a generic type, is generic "
            + "over the type parameters of the model and of every type containing it, with their "
            + "declared names. When two of them share a name, as in Outer<T>.Inner<T>, which the "
            + "compiler already warns about with CS0693, or one is named like the validator itself, "
            + "the validator cannot declare them. Nor can it declare one named like a member it "
            + "declares or reserves, since a type parameter shares the validator's declaration "
            + "space: Validate, ValidateAsync, ValidateInto, a name starting with two underscores, or an "
            + "underscore, a name and Validator, as in _addressValidator. No validator is generated, "
            + "and the Inject, Options and ASP.NET Core glue leave the type out. Rename the type "
            + "parameter.");

    private static readonly DiagnosticDescriptor ZV0037 = new DiagnosticDescriptor(
        id: "ZV0037",
        title: "Nested model that nests its model inside itself without end",
        messageFormat: "'{0}' nests '{1}' inside itself, so its validators would form an unbounded chain; validate it with [ValidateWith] or a [Must] rule",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "A property of a generic model is validated by the generated validator of its own "
            + "[Validate] model, closed over its type arguments. When that closing grows on every "
            + "round of nesting, as Node<Node<T>> does inside Node<T>, every validator takes the "
            + "validator of a larger closing, without end, so none of them could be constructed or "
            + "registered. The property is not validated as a nested model. Validate it with "
            + "[ValidateWith] or a [Must] rule.");

    private static readonly DiagnosticDescriptor ZV0038 = new DiagnosticDescriptor(
        id: "ZV0038",
        title: "Pipeline behavior applied to a closed form of a generic model",
        messageFormat: "'{0}' applies to '{1}', a closed form of the generic model '{2}'; a behaviour runs for every closing of a generic model, so name it as typeof({3})",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "A generic [Validate] model has one generated validator, generic over its type "
            + "parameters, so a pipeline behavior applies to all of its closings or to none. "
            + "AppliesTo naming one closing, such as typeof(Page<Order>), matches no validator and "
            + "the behavior never runs. Name the model's open form instead, typeof(Page<>).");

    private static readonly DiagnosticDescriptor ZV0041 = new DiagnosticDescriptor(
        id: "ZV0041",
        title: "Pipeline behavior without a Handle method of the validation shape",
        messageFormat: "'{0}' has no Handle method that matches a validation pipeline behavior, so it never runs; declare "
            + "Handle<TModel, TState>(TModel instance, TState state, Func<TModel, TState, ValidationResult> next), or for an "
            + "asynchronous behavior Handle<TModel, TState>(TModel instance, TState state, CancellationToken ct, "
            + "Func<TModel, TState, CancellationToken, ValueTask<ValidationResult>> next); a Handle<TModel> without the state is "
            + "the shape of Validation 2",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "Every pipeline behavior of a generated validator takes the validator as its state: Handle "
            + "has the type parameters TModel and TState, takes the state as its second parameter and passes "
            + "it on to next. A behavior still written as Handle<TModel>, or without a public static Handle "
            + "that has type parameters, is left out of the pipeline and reported here, instead of failing "
            + "inside the generated validator.");

    private static readonly DiagnosticDescriptor ZV0042 = new DiagnosticDescriptor(
        id: "ZV0042",
        title: "GenerateDefault requires a parameterless validator",
        messageFormat: "'{0}' requires nested validators. Remove GenerateDefault and supply them through the constructor or dependency injection.",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ZV0031 = new DiagnosticDescriptor(
        id: "ZV0031",
        title: "Two [Validate] models whose validators would have the same name",
        messageFormat: "The validator for '{0}' would be named '{1}', the same as the validator for {2}, so no validator is generated for these types; rename one of them",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "A nested model's validator is named after its containing types and itself, joined with "
            + "underscores: Outer.Request gets Outer_RequestValidator. A top-level Outer_Request in "
            + "the same namespace would get the same name, as would A.B_Request and A_B.Request. "
            + "No validator is generated for any of the models involved, and the Inject, Options and "
            + "ASP.NET Core glue leave them out. Rename one of the types.");

    /// <summary>
    /// ZV0026's model: a <c>[RuleMessage]</c> usage on a class that is not a custom rule. The
    /// location is the attribute's tree and span, so the step compares by value and stays cached
    /// across edits that do not touch the file, and the diagnostic is reported in the tree itself,
    /// where <c>#pragma warning disable</c> and per-file severity apply to it.
    /// </summary>
    private readonly record struct MisplacedRuleMessage(string ClassName, LocationInfo Location);

    private static readonly DiagnosticDescriptor ZV0027 = new DiagnosticDescriptor(
        id: "ZV0027",
        title: "Validation attribute applied to a property the generated validator cannot read",
        messageFormat: "'{0}' is applied to '{1}', which the generated validator cannot read because the property {2}",
        category: "ZeroAlloc.Validation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    // The exact MSBuild property name shared, unqualified, across every ZeroAlloc generator
    // package (issue #193). CompilerVisibleProperty in the package's build/buildTransitive
    // props makes it available here as build_property.<name>.
    private const string GeneratedAccessibilityProperty = "build_property.ZeroAllocGeneratedAccessibility";

    // The model's name for XML documentation: qualified by its containing types, so a nested
    // model reads Outer.Request, and without type arguments, whose angle brackets would raise
    // CS1570.
    private static readonly SymbolDisplayFormat DocumentationNameFormat = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.None);

    private enum GeneratedAccessibilityMode { Public, Internal }

    private readonly record struct GeneratedAccessibilityResult(GeneratedAccessibilityMode Mode, DiagnosticInfo? Diagnostic);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // ZV0019: read once per compilation, independent of whether any [Validate] class is
        // present, so an invalid value is reported even in a project with nothing to generate.
        var accessibility = context.AnalyzerConfigOptionsProvider
            .Select(static (provider, _) => ParseGeneratedAccessibility(provider));

        context.RegisterSourceOutput(accessibility, static (ctx, result) =>
        {
            if (result.Diagnostic is not null)
                ctx.ReportDiagnostic(result.Diagnostic.ToDiagnostic());
        });

        RegisterValidators(context, accessibility);
        RegisterMisplacedRuleMessage(context);
        SyncOnlyOptionsValidation.Register(context);
    }

    private static void RegisterValidators(
        IncrementalGeneratorInitializationContext context,
        IncrementalValueProvider<GeneratedAccessibilityResult> accessibility)
    {
        var validateClasses = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                ValidateAttributeFqn,
                // All four C# shapes — class, record (class), struct, record struct — hit
                // the same emission path; the downstream generator walks symbol properties
                // identically regardless of TypeKind. Note: Roslyn represents both
                // `record` and `record struct` with RecordDeclarationSyntax (kind
                // differs at the token level), so only three syntax types are needed.
                predicate: static (node, _) =>
                    node is ClassDeclarationSyntax
                         or RecordDeclarationSyntax
                         or StructDeclarationSyntax,
                transform: static (ctx, _) => new ValidatorTarget(ctx.TargetNode.SyntaxTree, ctx.TargetNode.Span));

        var behaviors = context.CompilationProvider
            .Select(static (compilation, _) =>
            {
                var (sync, async_) = BehaviorDiscoverer.DiscoverAll(compilation);
                return new BehaviorCache(EquatableArray.From(sync), EquatableArray.From(async_));
            });

        RegisterBehaviorDiagnostics(context);

        // Each validator is generated here, against the compilation, into a GeneratedValidator
        // that compares by value; the output step then only adds it. The generation depends on
        // the whole compilation, not just the model's file: a base type, a nested model, a custom
        // rule, a pipeline behavior or a referenced assembly can change what it produces, and the
        // warning probe compiles every validator's calls together, issue #241. So it reruns for
        // every compilation, as the syntax provider's own transform does, and the output step is
        // cached whenever it produces the same validator and diagnostics again, issue #209.
        var validators = validateClasses
            .Combine(behaviors)
            .Combine(accessibility.Select(static (result, _) => result.Mode))
            .Combine(context.CompilationProvider)
            .Select(static (input, ct) =>
                Generate(input.Left.Left.Left, input.Left.Left.Right, input.Left.Right, input.Right, ct))
            .WithTrackingName(ValidatorTrackingName);

        context.RegisterSourceOutput(validators, static (ctx, validator) =>
        {
            foreach (var diagnostic in validator.Diagnostics)
                ctx.ReportDiagnostic(diagnostic.ToDiagnostic());
            if (validator.HintName is not null && validator.Source is not null)
                ctx.AddSource(validator.HintName, validator.Source);
        });

        RegisterDeclaringTypes(context, validators);
    }

    /// <summary>
    /// The diagnostics about <c>[PipelineBehavior]</c> types, each reported once per compilation,
    /// not per model, and whether or not there is any <c>[Validate]</c> model.
    /// </summary>
    private static void RegisterBehaviorDiagnostics(IncrementalGeneratorInitializationContext context)
    {
        // ZV0035: a [PipelineBehavior] type without IPipelineBehavior, which DiscoverAll leaves
        // out, issue #288.
        var missingInterface = context.CompilationProvider
            .Select(static (compilation, _) => FindMissingPipelineBehaviorInterface(compilation));

        context.RegisterSourceOutput(missingInterface, static (ctx, diagnostics) =>
        {
            foreach (var diagnostic in diagnostics)
                ctx.ReportDiagnostic(diagnostic.ToDiagnostic());
        });

        // ZV0041: a [PipelineBehavior] whose Handle does not take the validator as state, which
        // DiscoverAll leaves out, issue #410. Reported once per compilation, as ZV0035 is.
        var missingHandle = context.CompilationProvider
            .Select(static (compilation, _) => FindMissingHandleMethod(compilation));

        context.RegisterSourceOutput(missingHandle, static (ctx, diagnostics) =>
        {
            foreach (var diagnostic in diagnostics)
                ctx.ReportDiagnostic(diagnostic.ToDiagnostic());
        });

        // ZV0038: a [PipelineBehavior] whose AppliesTo names a closed form of a generic
        // [Validate] model, which no validator matches. Reported once per compilation, as ZV0035
        // is, issue #238.
        var closedAppliesTo = context.CompilationProvider
            .Select(static (compilation, _) => FindClosedGenericAppliesTo(compilation));

        context.RegisterSourceOutput(closedAppliesTo, static (ctx, diagnostics) =>
        {
            foreach (var diagnostic in diagnostics)
                ctx.ReportDiagnostic(diagnostic.ToDiagnostic());
        });
    }

    /// <summary>
    /// Reports the diagnostics about the usages on each type a validator walks, once per type,
    /// issue #290. A plain base type is walked by every <c>[Validate]</c> model deriving from it,
    /// and each model's generation runs on its own, so none of them can tell whether another
    /// reports the usage. The types the validators walk are merged per declaring type instead,
    /// and each one's usages are checked in its own step. A diagnostic that depends on the usage
    /// alone, such as an unknown message placeholder, is found there; one that depends on the
    /// model, such as a <c>[Must]</c> method the model cannot call, is found by the model's
    /// generation and reported there once however many models find it. The step reruns for every
    /// compilation, as the generation does, and its output is cached while it finds the same
    /// diagnostics, so an edit to one derived model does not report the base type's usages again.
    /// </summary>
    private static void RegisterDeclaringTypes(
        IncrementalGeneratorInitializationContext context,
        IncrementalValuesProvider<GeneratedValidator> validators)
    {
        var declaringTypes = validators
            .SelectMany(static (validator, _) => validator.Walks.Values)
            .Collect()
            .SelectMany(static (walks, _) => DeclaringTypes.Merge(walks))
            .Combine(context.CompilationProvider)
            .Select(static (input, ct) => ReportDeclaringType(input.Left, input.Right, ct))
            .WithTrackingName(DeclaringTypeTrackingName);

        context.RegisterSourceOutput(declaringTypes, static (ctx, type) =>
        {
            foreach (var diagnostic in type.Diagnostics)
                ctx.ReportDiagnostic(diagnostic.ToDiagnostic());
        });
    }

    /// <summary>
    /// The diagnostics about the usages on the type <paramref name="usages"/> describes: those
    /// <see cref="ReportUsageDiagnostics"/> finds for each construction the validators walk, and
    /// the shared ones the models' generations found, each once.
    /// </summary>
    private static DeclaringTypeDiagnostics ReportDeclaringType(DeclaringTypeUsages usages, Compilation compilation, System.Threading.CancellationToken ct)
    {
        var sink = new DiagnosticSink();
        foreach (var construction in usages.Constructions)
        {
            ct.ThrowIfCancellationRequested();
            if (DeclaringTypes.Resolve(construction, compilation) is { } type)
                ReportUsageDiagnostics(sink, type, construction, compilation);
        }

        var diagnostics = new List<DiagnosticInfo>();
        AddDistinct(diagnostics, sink.ToEquatableArray());
        AddDistinct(diagnostics, usages.Shared);
        return new DeclaringTypeDiagnostics(usages.Key, EquatableArray.From(diagnostics));
    }

    private static void AddDistinct(List<DiagnosticInfo> diagnostics, EquatableArray<DiagnosticInfo> found)
    {
        foreach (var diagnostic in found)
        {
            if (!diagnostics.Contains(diagnostic))
                diagnostics.Add(diagnostic);
        }
    }

    /// <summary>
    /// The diagnostics about the usages on <paramref name="type"/> that depend on the usage alone,
    /// not on the model walking it: for each property whose rules a validator reads, ZV0011 and
    /// ZV0012 for its <c>[ValidateWith]</c>, ZV0018 for a repeated rule, and what
    /// <see cref="RuleEmitter.ReportRuleUsageDiagnostics"/> finds in its rules; then ZV0024 and
    /// ZV0027, from <see cref="ReportUnreadValidationAttributeDiagnostics"/>.
    /// </summary>
    private static void ReportUsageDiagnostics(DiagnosticSink ctx, INamedTypeSymbol type, TypeConstruction construction, Compilation compilation)
    {
        var ruleProperties = new HashSet<string>(construction.RuleProperties, StringComparer.Ordinal);
        foreach (var member in type.GetMembers())
        {
            if (member is not IPropertySymbol prop || !ruleProperties.Contains(prop.Name)) continue;

            if (FindValidateWithAttribute(prop) is { } validateWithAttr)
            {
                ReportZV0011IfApplicable(ctx, prop, member, validateWithAttr, compilation);
                ReportZV0012IfApplicable(ctx, prop, member, validateWithAttr, compilation);
            }
            ReportDuplicateRuleAttributes(ctx, prop);
            RuleEmitter.ReportRuleUsageDiagnostics(ctx, prop, compilation);
        }

        ReportUnreadValidationAttributeDiagnostics(ctx, type, construction, compilation);
    }

    // ZV0026: [RuleMessage] is read only for custom rules. Independent of [Validate], so a
    // misplaced one is reported even in a project with nothing to generate.
    private static void RegisterMisplacedRuleMessage(IncrementalGeneratorInitializationContext context)
    {
        var misplaced = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                RuleMessageFqn,
                predicate: static (node, _) => node is ClassDeclarationSyntax or RecordDeclarationSyntax,
                transform: static (ctx, ct) => FindMisplacedRuleMessage(ctx, ct))
            .Where(static m => m is not null)
            .Select(static (m, _) => m!.Value)
            .WithTrackingName(MisplacedRuleMessageTrackingName);

        context.RegisterSourceOutput(misplaced, static (ctx, message) =>
            ctx.ReportDiagnostic(Diagnostic.Create(ZV0026, message.Location.ToLocation(), message.ClassName)));
    }

    private static MisplacedRuleMessage? FindMisplacedRuleMessage(GeneratorAttributeSyntaxContext ctx, System.Threading.CancellationToken ct)
    {
        if (ctx.TargetSymbol is not INamedTypeSymbol type || CustomRules.TryGetRuleValueType(type, out _))
            return null;
        if (ctx.Attributes.IsDefaultOrEmpty
            || ctx.Attributes[0].ApplicationSyntaxReference?.GetSyntax(ct) is not { } syntax)
            return null;

        return new MisplacedRuleMessage(type.Name, new LocationInfo(syntax.SyntaxTree, syntax.Span));
    }

    // ZV0019: "Public" and "Internal" are the only allowed values, compared case-insensitively;
    // an unset or empty property defaults to Public, unchanged since before #193. Any other
    // value is an error, and every validator in the compilation falls back to Public so the
    // rest of the build still reflects today's behavior instead of silently going internal.
    private static GeneratedAccessibilityResult ParseGeneratedAccessibility(AnalyzerConfigOptionsProvider provider)
    {
        if (!provider.GlobalOptions.TryGetValue(GeneratedAccessibilityProperty, out var raw) || raw.Length == 0)
            return new GeneratedAccessibilityResult(GeneratedAccessibilityMode.Public, null);

        if (string.Equals(raw, "Public", StringComparison.OrdinalIgnoreCase))
            return new GeneratedAccessibilityResult(GeneratedAccessibilityMode.Public, null);
        if (string.Equals(raw, "Internal", StringComparison.OrdinalIgnoreCase))
            return new GeneratedAccessibilityResult(GeneratedAccessibilityMode.Internal, null);

        var diagnostic = DiagnosticInfo.Create(ZV0019, Location.None, ZV0019.DefaultSeverity, [raw]);
        return new GeneratedAccessibilityResult(GeneratedAccessibilityMode.Public, diagnostic);
    }

    /// <summary>
    /// Generates the validator for the <c>[Validate]</c> declaration at <paramref name="target"/>
    /// in <paramref name="compilation"/>, with the diagnostics found, as a value that compares
    /// equal whenever the same validator and diagnostics are produced again.
    /// </summary>
    private static GeneratedValidator Generate(
        ValidatorTarget target, BehaviorCache allBehaviors, GeneratedAccessibilityMode mode,
        Compilation compilation, System.Threading.CancellationToken ct)
    {
        var diagnostics = new DiagnosticSink();
        var classSymbol = ResolveTarget(target, compilation, ct);
        var output = classSymbol is null ? default : Emit(diagnostics, classSymbol, allBehaviors, mode, compilation);

        // A model that gets no validator walks nothing: its usages are moot until it gets one.
        var walks = classSymbol is not null && output.HintName is not null
            ? DeclaringTypes.Walk(classSymbol, compilation, diagnostics)
            : EquatableArray<TypeWalk>.Empty;
        return new GeneratedValidator(output.HintName, output.Source, diagnostics.ToEquatableArray(), walks);
    }

    /// <summary>
    /// The type declared at <paramref name="target"/>. The tree belongs to
    /// <paramref name="compilation"/>, since the syntax provider found the declaration in it.
    /// </summary>
    private static INamedTypeSymbol? ResolveTarget(ValidatorTarget target, Compilation compilation, System.Threading.CancellationToken ct)
    {
        var node = target.Tree.GetRoot(ct).FindNode(target.Span, getInnermostNodeForTie: true);
        for (var current = node; current is not null; current = current.Parent)
        {
            if (current is BaseTypeDeclarationSyntax declaration && declaration.Span == target.Span)
                return compilation.GetSemanticModel(target.Tree).GetDeclaredSymbol(declaration, ct) as INamedTypeSymbol;
        }
        return null;
    }

    private static (string? HintName, string? Source) Emit(DiagnosticSink ctx, INamedTypeSymbol classSymbol, BehaviorCache allBehaviors, GeneratedAccessibilityMode mode, Compilation compilation)
    {
        if (ReportModelWithoutValidator(ctx, classSymbol, compilation))
            return default;

        // ZV0014 — surface mutability hazard on non-readonly structs. Generator
        // still proceeds to emit the validator; the warning is informational.
        if (classSymbol.TypeKind == TypeKind.Struct && !classSymbol.IsReadOnly)
        {
            ctx.Report(ZV0014,
                classSymbol.Locations.FirstOrDefault() ?? Location.None,
                classSymbol.ToDisplayString());
        }

        var modelFqn = classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var (syncBehaviors, asyncBehaviors) = BehaviorDiscoverer.ForModel(
            allBehaviors.Sync, allBehaviors.Async, modelFqn, BehaviorDiscoverer.UnboundName(classSymbol));

        ReportNestedDiagnostics(ctx, classSymbol, compilation);
        ReportDuplicateOrderDiagnostics(ctx, compilation, classSymbol, syncBehaviors, asyncBehaviors, classSymbol.ToDisplayString());

        var namespaceName = GeneratedCalls.NamespaceOf(classSymbol);

        // The validator is a top-level class in the model's namespace, so it names the model by
        // its fully qualified name: a model nested in another type is not in scope by its simple
        // name there, issue #207. GeneratedValidatorNames documents the validator's own name.
        var validatorName = GeneratedValidatorNames.ValidatorName(classSymbol);
        var modelName = modelFqn;

        var sb = new System.Text.StringBuilder();
        EmitFileHeader(sb, namespaceName, classSymbol, validatorName, modelName, mode, compilation);

        var nestedFields = RuleEmitter.CollectNestedValidatorFields(classSymbol, compilation);
        EmitFieldsAndConstructor(sb, ctx, classSymbol, validatorName, nestedFields);

        // 1.5.3: shared collector so both sync (Validate) and async (ValidateAsync)
        // emission paths populate the same set of static fields ([Matches] regexes and
        // user-defined rule instances). Emitting the declarations once after both paths
        // run guarantees each field appears exactly once at class scope
        // (no CS0102 duplicate-member errors when both paths reference the same prop).
        var fields = new GeneratedFields();
        // Every chain lambda is static, so the validator reaches its nested validators, the only
        // instance fields its body reads, through the pipeline state, #410.
        var chains = BehaviorChains.For(classSymbol, readsInstanceState: nestedFields.Count > 0);
        if (RuleEmitter.RequiresAsync(classSymbol, compilation))
        {
            EmitThrowingValidateMethod(sb, classSymbol, modelName);
            EmitAsyncValidation(sb, classSymbol, compilation, modelName, asyncBehaviors, fields, chains);
        }
        else
        {
            EmitValidateMethod(sb, classSymbol, compilation, modelName, syncBehaviors, fields, chains);
            EmitValidateIntoOverride(sb, classSymbol, compilation, modelName, syncBehaviors, fields);
            EmitValidateAsyncOverride(sb, classSymbol, compilation, modelName, asyncBehaviors, fields, chains);
        }

        fields.AppendDeclarations(sb);

        sb.AppendLine("}");

        return (GeneratedValidatorNames.HintName(classSymbol), sb.ToString());
    }

    /// <summary>
    /// The synchronous <c>Validate</c>, with the body inlined into the chain of the model's
    /// synchronous pipeline behaviors when it has any, emitted through <paramref name="chains"/>.
    /// </summary>
    private static void EmitValidateMethod(
        System.Text.StringBuilder sb,
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        string modelName,
        List<global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> syncBehaviors,
        GeneratedFields fields,
        BehaviorChains chains)
    {
        sb.AppendLine("    /// <inheritdoc/>");
        sb.AppendLine($"    public override global::ZeroAlloc.Validation.ValidationResult Validate({modelName} instance)");
        sb.AppendLine("    {");
        if (syncBehaviors.Count == 0)
        {
            RuleEmitter.EmitValidateBody(sb, classSymbol, compilation, "instance", fields);
        }
        else
        {
            var fullyQualifiedModel = classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var syncShape = new global::ZeroAlloc.Pipeline.Generators.PipelineShape
            {
                TypeArguments           = new[] { fullyQualifiedModel },
                OuterParameterNames     = new[] { "instance" },
                LambdaParameterPrefixes = new[] { "r" },
                InnermostBodyFactory    = depth =>
                {
                    var paramName = depth == 0 ? "instance" : $"r{depth}";
                    return "{\n"
                        + RuleEmitter.EmitValidateBodyAsString(classSymbol, compilation, paramName, fields, chains.StateAt(depth))
                        + "        }";
                }
            };
            var chain = chains.Emit(syncBehaviors, syncShape);
            sb.AppendLine($"        return {chain};");
        }
        sb.AppendLine("    }");
    }

    /// <summary>
    /// The <c>ValidateInto</c> override, issue #438: the rule body again, adding to the caller's
    /// buffer, so a generated parent builds no result array per nested child. A model with
    /// synchronous pipeline behaviors keeps the base implementation, which calls <c>Validate</c>,
    /// so its behaviors still run when it is nested; so does one that must validate
    /// asynchronously, whose <c>Validate</c> throws.
    /// </summary>
    private static void EmitValidateIntoOverride(
        System.Text.StringBuilder sb,
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        string modelName,
        List<global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> syncBehaviors,
        GeneratedFields fields)
    {
        if (syncBehaviors.Count > 0)
            return;

        sb.AppendLine();
        sb.AppendLine("    /// <inheritdoc/>");
        sb.AppendLine($"    public override void ValidateInto({modelName} instance, ref global::ZeroAlloc.Validation.Internal.FailureBuffer buffer)");
        sb.AppendLine("    {");
        RuleEmitter.EmitValidateBody(sb, classSymbol, compilation, "instance", fields, into: true);
        sb.AppendLine("    }");
    }

    /// <summary>
    /// The synchronous <c>Validate</c> of a model that must validate asynchronously, as
    /// <see cref="RuleEmitter.RequiresAsync"/> decides. It cannot run the asynchronous rules, and
    /// skipping them would report a model valid that is not, so it always throws, whatever the
    /// model's values, instead of throwing only when an asynchronous rule would have run. Its
    /// synchronous pipeline behaviors would only wrap the throw, so none are applied.
    /// </summary>
    private static void EmitThrowingValidateMethod(System.Text.StringBuilder sb, INamedTypeSymbol classSymbol, string modelName)
    {
        var message = $"'{classSymbol.ToDisplayString()}' has asynchronous validation rules, which Validate cannot run; call ValidateAsync instead.";
        sb.AppendLine("    /// <inheritdoc/>");
        sb.AppendLine("    /// <exception cref=\"global::System.NotSupportedException\">Always: the model has asynchronous validation rules; call <c>ValidateAsync</c> instead.</exception>");
        sb.AppendLine($"    public override global::ZeroAlloc.Validation.ValidationResult Validate({modelName} instance)");
        sb.AppendLine($"        => throw new global::System.NotSupportedException(\"{RuleEmitter.EscapeString(message)}\");");
    }

    /// <summary>
    /// The asynchronous validation of a model that must validate asynchronously: a private
    /// <c>async</c> method holding the body, which awaits each asynchronous rule and nested
    /// validator in declaration order, and the <c>ValidateAsync</c> override calling it, through
    /// the model's asynchronous pipeline behaviors when it has any, emitted through
    /// <paramref name="chains"/>. The body is a static method unless it reads the nested
    /// validators; then it is an instance method, issue #294.
    /// </summary>
    private static void EmitAsyncValidation(
        System.Text.StringBuilder sb,
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        string modelName,
        List<global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> asyncBehaviors,
        GeneratedFields fields,
        BehaviorChains chains)
    {
        const string core = "__ValidateAsyncCore";
        const string ct = GeneratedCalls.CancellationToken;

        string call;
        if (asyncBehaviors.Count == 0)
        {
            call = $"{core}(instance, {ct})";
        }
        else
        {
            var asyncShape = new global::ZeroAlloc.Pipeline.Generators.PipelineShape
            {
                TypeArguments           = new[] { classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) },
                OuterParameterNames     = new[] { "instance", ct },
                LambdaParameterPrefixes = new[] { "r", "c" },
                InnermostBodyFactory    = depth => depth == 0
                    ? $"{{\n            return {core}(instance, {ct});\n        }}"
                    : $"{{\n            return {(chains.StateAt(depth) is { } state ? state + "." : "")}{core}(r{depth}, c{depth});\n        }}",
            };
            call = chains.Emit(asyncBehaviors, asyncShape);
        }

        sb.AppendLine();
        sb.AppendLine("    /// <inheritdoc/>");
        sb.AppendLine($"    public override {RuleEmitter.AsyncResultType} ValidateAsync({modelName} instance, global::System.Threading.CancellationToken {ct} = default)");
        sb.AppendLine($"        => {call};");
        sb.AppendLine();
        var modifiers = chains.ReadsInstanceState ? "private async" : "private static async";
        sb.AppendLine($"    {modifiers} {RuleEmitter.AsyncResultType} {core}({modelName} instance, global::System.Threading.CancellationToken {ct})");
        sb.AppendLine("    {");
        RuleEmitter.EmitValidateBody(sb, classSymbol, compilation, "instance", fields);
        sb.AppendLine("    }");
    }

    /// <summary>
    /// The <c>ValidateAsync</c> override of a synchronous model with asynchronous pipeline
    /// behaviors, with the body inlined into their chain, emitted through <paramref name="chains"/>.
    /// </summary>
    private static void EmitValidateAsyncOverride(
        System.Text.StringBuilder sb,
        INamedTypeSymbol classSymbol,
        Compilation compilation,
        string modelName,
        List<global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> asyncBehaviors,
        GeneratedFields fields,
        BehaviorChains chains)
    {
        if (asyncBehaviors.Count == 0)
            return;

        var fullyQualifiedModel = classSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var asyncShape = new global::ZeroAlloc.Pipeline.Generators.PipelineShape
        {
            TypeArguments           = new[] { fullyQualifiedModel },
            OuterParameterNames     = new[] { "instance", "ct" },
            LambdaParameterPrefixes = new[] { "r", "c" },
            InnermostBodyFactory    = depth =>
            {
                var paramName = depth == 0 ? "instance" : $"r{depth}";
                // Inline the full validation logic, but each `return new ValidationResult(...);\n`
                // must be wrapped in ValueTask.FromResult. Replace the terminal fragment.
                const string returnPrefix = "return new global::ZeroAlloc.Validation.ValidationResult(";
                const string wrapOpen     = "return global::System.Threading.Tasks.ValueTask.FromResult(new global::ZeroAlloc.Validation.ValidationResult(";
                // wrapClose adds one extra closing paren for FromResult(...) and the semicolon.
                // The closing paren for ValidationResult(...) is already included in the matched substring.
                const string wrapClose    = ");";
                var body = RuleEmitter.EmitValidateBodyAsString(classSymbol, compilation, paramName, fields, chains.StateAt(depth));
                var asyncBody = WrapReturnSites(body, returnPrefix, wrapOpen, wrapClose);
                return "{\n" + asyncBody + "        }";
            }
        };
        var chain = chains.Emit(asyncBehaviors, asyncShape);
        sb.AppendLine();
        sb.AppendLine("    /// <inheritdoc/>");
        sb.AppendLine($"    public override global::System.Threading.Tasks.ValueTask<global::ZeroAlloc.Validation.ValidationResult> ValidateAsync({modelName} instance, global::System.Threading.CancellationToken ct = default)");
        sb.AppendLine($"        => {chain};");
    }

    /// <summary>
    /// Replaces every <c>return new ValidationResult(...);</c> pattern in the body by
    /// wrapping the whole construct in <c>ValueTask.FromResult(…)</c>.
    /// </summary>
    private static string WrapReturnSites(string body, string returnPrefix, string wrapOpen, string wrapClose)
    {
        var result = new System.Text.StringBuilder(body.Length + 128);
        int pos = 0;
        while (pos < body.Length)
        {
            int start = body.IndexOf(returnPrefix, pos, StringComparison.Ordinal);
            if (start < 0)
            {
                result.Append(body, pos, body.Length - pos);
                break;
            }
            result.Append(body, pos, start - pos);
            result.Append(wrapOpen);
            // Find the matching semicolon that ends the return statement.
            // The return statement is: return new ValidationResult(...);
            // We need to find the ';' that terminates it (accounting for nested parens).
            int valueStart = start + returnPrefix.Length;
            int depth2 = 1; // one open paren from returnPrefix
            int i = valueStart;
            while (i < body.Length && depth2 > 0)
            {
                if (body[i] == '(') depth2++;
                else if (body[i] == ')') depth2--;
                i++;
            }
            // i now points just past the closing ')'; body[i] should be ';'
            result.Append(body, valueStart, i - valueStart); // includes final ')'
            result.Append(wrapClose);  // closes ValueTask.FromResult( — ValidationResult's ')' was already in matched
            pos = i + 1; // skip original ';'
        }
        // Also wrap the nested-path terminal (emitted by EmitNestedPath / collection paths)
        result.Replace(
            "return _buf.ToResult();",
            "return global::System.Threading.Tasks.ValueTask.FromResult(_buf.ToResult());");
        return result.ToString();
    }

    private static void EmitFileHeader(
        System.Text.StringBuilder sb,
        string? namespaceName,
        INamedTypeSymbol classSymbol,
        string validatorName,
        string modelName,
        GeneratedAccessibilityMode mode,
        Compilation compilation)
    {
        // Shared with MethodCallProbe, which compiles the validator's calls in this same context.
        GeneratedCalls.AppendPreamble(sb, namespaceName);

        var lifetimeFqn = classSymbol.GetAttributes()
            .Select(a => a.AttributeClass?.ToDisplayString())
            .FirstOrDefault(fqn => fqn is TransientFqn or ScopedFqn or SingletonFqn);

        if (lifetimeFqn is not null)
            sb.AppendLine($"[global::{lifetimeFqn}]");

        // Every publicly visible generated member carries documentation. The <auto-generated>
        // header suppresses analyzer diagnostics but not compiler ones, so an undocumented
        // public member raises CS1591 in any consumer with GenerateDocumentationFile enabled.
        // Documenting rather than suppressing also puts these members in the consumer's own
        // XML documentation file, which a #pragma would not.
        sb.AppendLine($"/// <summary>Validates <c>{classSymbol.ToDisplayString(DocumentationNameFormat)}</c> instances against the rules declared on the type.</summary>");
        // The validator follows the model's effective accessibility. A public validator over an
        // internal model fails with CS9338 and CS0051, issue #184. Extended for issue #193
        // point 3: the validator is public only if the model itself is effectively public AND
        // every type its constructor takes is too: ValidatorFor<TNested> for each nested
        // [Validate] model, issue #246, and each [ValidateWith] validator. Otherwise the public
        // constructor would take a less-accessible parameter and fail with CS0051, exactly the
        // case point 3 reported. With ZeroAllocGeneratedAccessibility=Internal, every validator
        // is internal regardless.
        var accessibility = mode == GeneratedAccessibilityMode.Public && NestedValidatorAccessibility.WouldBePublic(classSymbol, compilation)
            ? "public"
            : "internal";

        // A generic model's validator is generic over the model's type parameters and those of
        // every type containing it, with their declared names and constraints, issue #238. One
        // <typeparam> each: a partial set would raise CS1712.
        var typeParameters = GenericSignature.TypeParameters(classSymbol);
        for (var i = 0; i < typeParameters.Count; i++)
            sb.AppendLine($"/// <typeparam name=\"{typeParameters[i].Name}\">The <c>{typeParameters[i].Name}</c> type parameter of the validated model.</typeparam>");
        sb.AppendLine($"{accessibility} sealed partial class {validatorName}{GenericSignature.ParameterList(typeParameters)} : ValidatorFor<{modelName}>");
        var clauses = GenericSignature.ConstraintClauses(typeParameters);
        for (var i = 0; i < clauses.Count; i++)
            sb.AppendLine($"    {clauses[i]}");
        sb.AppendLine("{");
    }

    private static void EmitFieldsAndConstructor(
        System.Text.StringBuilder sb,
        DiagnosticSink ctx,
        INamedTypeSymbol classSymbol,
        string validatorName,
        List<(string FieldName, string ParamName, string QualifiedValidatorType, string MemberDescription)> nestedFields)
    {
        var generateDefault = GeneratedValidatorReach.GeneratesDefault(classSymbol);
        if (nestedFields.Count == 0)
        {
            if (generateDefault)
            {
                var validatorType = validatorName + GenericSignature.ParameterList(GenericSignature.TypeParameters(classSymbol));
                sb.AppendLine("    /// <summary>Gets the cached validator. Concurrent first reads can create separate instances.</summary>");
                sb.AppendLine($"    public static {validatorType} Default => field ??= new();");
                sb.AppendLine();
            }
            return;
        }

        if (generateDefault)
            ctx.Report(ZV0042, FindValidateAttributeLocation(classSymbol), validatorName);

        RuleEmitter.AppendNestedValidatorFields(sb, nestedFields);

        sb.AppendLine();

        sb.AppendLine($"    /// <summary>Initialises a new <c>{validatorName}</c> with the validators for its nested members.</summary>");
        // Parameter types are not named in the text: a constructed generic such as
        // ValidatorFor<Foo> would put raw angle brackets in the XML and raise CS1570.
        // The member is named by RuleEmitter.CollectNestedValidatorFields instead.
        foreach (var (_, paramName, _, memberDescription) in nestedFields)
            sb.AppendLine($"    /// <param name=\"{paramName}\">The validator for the nested <c>{memberDescription}</c> member.</param>");

        sb.Append($"    public {validatorName}(");
        for (int fi = 0; fi < nestedFields.Count; fi++)
        {
            var (_, paramName, qualifiedType, _) = nestedFields[fi];
            if (fi > 0) sb.Append(", ");
            sb.Append($"{qualifiedType} {paramName}");
        }
        sb.AppendLine(")");
        sb.AppendLine("    {");
        foreach (var (fieldName, paramName, _, _) in nestedFields)
            sb.AppendLine($"        {fieldName} = {paramName};");
        sb.AppendLine("    }");
        sb.AppendLine();
    }

    private static void ReportDuplicateOrderDiagnostics(
        DiagnosticSink ctx,
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        List<global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> sync,
        List<global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo> async_,
        string modelName)
    {
        var all = new List<global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo>(sync.Count + async_.Count);
        all.AddRange(sync);
        all.AddRange(async_);

        var seen = new System.Collections.Generic.Dictionary<int, global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo>();
        for (int i = 0; i < all.Count; i++)
        {
            var b = all[i];
            if (seen.TryGetValue(b.Order, out var first))
            {
                ctx.Report(ZV0015,
                    ResolveDuplicateOrderLocation(compilation, classSymbol, b),
                    b.Order.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    modelName,
                    DescribeBehavior(first));
            }
            else
            {
                seen[b.Order] = b;
            }
        }
    }

    /// <summary>
    /// Where ZV0015 should point for the second (colliding) behavior: its own
    /// <c>[PipelineBehavior]</c> attribute when that can be recovered, otherwise the model's own
    /// <c>[Validate]</c> attribute — issue #247, so the diagnostic never reports at
    /// <see cref="Location.None"/>. Pure function of the compilation and the two symbols
    /// involved, so it is unit-testable without generating a validator.
    /// </summary>
    internal static Location ResolveDuplicateOrderLocation(
        Compilation compilation,
        INamedTypeSymbol classSymbol,
        global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo secondBehavior)
        => FindBehaviorAttributeLocation(secondBehavior, compilation)
            ?? FindValidateAttributeLocation(classSymbol);

    /// <summary>
    /// ZV0035 for each <c>[PipelineBehavior]</c> type in <paramref name="compilation"/> that does
    /// not implement <c>IPipelineBehavior</c>, at its attribute, as ZV0015 is. The fix named
    /// depends on whether the type is static, since a static class cannot implement an interface.
    /// </summary>
    private static EquatableArray<DiagnosticInfo> FindMissingPipelineBehaviorInterface(Compilation compilation)
    {
        var diagnostics = new DiagnosticSink();
        foreach (var candidate in BehaviorDiscoverer.DiscoverMissingInterface(compilation))
        {
            diagnostics.Report(ZV0035,
                FindBehaviorAttributeLocation(candidate.BehaviorTypeName, compilation),
                DescribeBehavior(candidate.BehaviorTypeName),
                candidate.IsStatic
                    ? "make the class non-static and implement IPipelineBehavior"
                    : "implement IPipelineBehavior");
        }
        return diagnostics.ToEquatableArray();
    }

    /// <summary>
    /// ZV0041 for each <c>[PipelineBehavior]</c> type whose <c>Handle</c> does not take the
    /// validator as state, at its attribute, or at the type when the attribute is not in source.
    /// </summary>
    private static EquatableArray<DiagnosticInfo> FindMissingHandleMethod(Compilation compilation)
    {
        var diagnostics = new DiagnosticSink();
        foreach (var behavior in BehaviorDiscoverer.DiscoverMissingHandle(compilation))
        {
            var location = FindBehaviorAttributeLocation(behavior.BehaviorTypeName, compilation)
                ?? BehaviorDiscoverer.ResolveSymbol(compilation, behavior.BehaviorTypeName)?.Locations.FirstOrDefault()
                ?? Location.None;
            diagnostics.Report(ZV0041, location, DescribeBehavior(behavior));
        }
        return diagnostics.ToEquatableArray();
    }

    /// <summary>
    /// ZV0038 for each <c>[PipelineBehavior]</c> whose <c>AppliesTo</c> names a closed form of a
    /// generic <c>[Validate]</c> model, such as <c>typeof(Page&lt;Order&gt;)</c>, at its attribute.
    /// The model has one validator for all of its closings, which matches the open form,
    /// <c>typeof(Page&lt;&gt;)</c>, so the behavior applies to no validator, issue #238.
    /// </summary>
    private static EquatableArray<DiagnosticInfo> FindClosedGenericAppliesTo(Compilation compilation)
    {
        var diagnostics = new DiagnosticSink();
        var (behaviors, async_) = BehaviorDiscoverer.DiscoverAll(compilation);
        behaviors.AddRange(async_);
        for (var i = 0; i < behaviors.Count; i++)
        {
            var behavior = behaviors[i];
            if (behavior.AppliesTo is null
                || BehaviorDiscoverer.ResolveSymbol(compilation, behavior.BehaviorTypeName) is not { } symbol
                || BehaviorDiscoverer.AppliesToType(symbol) is not { } appliesTo
                || !GeneratedValidatorReach.IsGeneric(appliesTo)
                || BehaviorDiscoverer.IsOpenForm(appliesTo)
                || !HasValidateAttribute(appliesTo.OriginalDefinition))
                continue;

            diagnostics.Report(ZV0038,
                FindBehaviorAttributeLocation(behavior.BehaviorTypeName, compilation) ?? Location.None,
                DescribeBehavior(behavior),
                appliesTo.ToDisplayString(),
                appliesTo.OriginalDefinition.ToDisplayString(),
                BehaviorDiscoverer.UnboundName(appliesTo.OriginalDefinition, qualified: false));
        }
        return diagnostics.ToEquatableArray();
    }

    /// <summary>
    /// Resolves the location of the <c>[PipelineBehavior]</c> (or subclass) attribute applied to
    /// <paramref name="behavior"/>'s type, or null when the type has no such syntax in this
    /// compilation — either it could not be re-resolved (e.g. an ambiguous name across
    /// assemblies), or it and its attribute came from a referenced assembly rather than source.
    /// </summary>
    internal static Location? FindBehaviorAttributeLocation(
        global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo behavior, Compilation compilation)
        => FindBehaviorAttributeLocation(behavior.BehaviorTypeName, compilation);

    private static Location? FindBehaviorAttributeLocation(string behaviorTypeName, Compilation compilation)
    {
        var symbol = BehaviorDiscoverer.ResolveSymbol(compilation, behaviorTypeName);
        if (symbol is null) return null;

        foreach (var attr in symbol.GetAttributes())
        {
            for (var attrClass = attr.AttributeClass; attrClass is not null; attrClass = attrClass.BaseType)
            {
                if (string.Equals(attrClass.ToDisplayString(), PipelineBehaviorAttributeFqn, StringComparison.Ordinal))
                    return attr.ApplicationSyntaxReference?.GetSyntax().GetLocation();
            }
        }
        return null;
    }

    /// <summary>The simple type name the user wrote, e.g. "LoggingBehavior" from "global::App.LoggingBehavior".</summary>
    internal static string DescribeBehavior(global::ZeroAlloc.Pipeline.Generators.PipelineBehaviorInfo behavior)
        => DescribeBehavior(behavior.BehaviorTypeName);

    private static string DescribeBehavior(string name)
    {
        var lastSeparator = name.LastIndexOfAny(['.', '+']);
        return lastSeparator >= 0 ? name.Substring(lastSeparator + 1) : name;
    }

    /// <summary>
    /// The diagnostics about <paramref name="classSymbol"/>'s methods, and about its properties'
    /// usages that depend on the model: the methods the rules call and the calls the validator
    /// makes. A usage declared on a <c>[Validate]</c> base type is left to that type's own
    /// generation when it fails there too, as
    /// <see cref="MethodReachability.FindReportingBaseValidator"/> decides. A usage declared on
    /// another type than the model is recorded through <see cref="UsageSink"/>, so the step of
    /// that type reports it once, however many models find it, issue #290. The usages that do not
    /// depend on the model are reported by that step alone, from <see cref="ReportUsageDiagnostics"/>.
    /// </summary>
    private static void ReportNestedDiagnostics(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        ReportExpandingNesting(ctx, classSymbol, compilation);
        ReportCustomValidationDiagnostics(ctx, classSymbol, compilation);
        ReportInaccessibleBaseMemberDiagnostics(ctx, classSymbol, compilation);
        ReportSkipWhenDiagnostics(ctx, classSymbol, compilation);
        ReportMirroredCallWarnings(ctx, classSymbol, compilation);
        ReportObsoleteErrorRuleReads(ctx, classSymbol, compilation);
        ReportObsoleteErrorNestedReads(ctx, classSymbol, compilation);
    }

    /// <summary>
    /// ZV0037 for each property of a generic model that <see cref="ExpandingComposition"/> finds
    /// nesting a model inside itself without end, at the property. It is not composed, so the
    /// validator takes no validator for it, issue #238. A property declared on a base type is
    /// reported through that type's step, once however many models find it.
    /// </summary>
    private static void ReportExpandingNesting(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        var expanding = ExpandingComposition.Properties(classSymbol, compilation);
        for (var i = 0; i < expanding.Count; i++)
        {
            var prop = expanding[i];
            UsageSink(ctx, classSymbol, prop.ContainingType).Report(ZV0037,
                prop.Locations.FirstOrDefault(l => l.IsInSource) ?? FindValidateAttributeLocation(classSymbol),
                classSymbol.ToDisplayString(),
                prop.Type.ToDisplayString());
        }
    }

    /// <summary>
    /// The sink for a diagnostic about a usage declared on <paramref name="declaringType"/> that
    /// <paramref name="classSymbol"/>'s generation reports: its own for a usage on the model, and
    /// otherwise one shared with every other model walking that type, whose step reports each
    /// such diagnostic once, issue #290.
    /// </summary>
    private static DiagnosticSink UsageSink(DiagnosticSink ctx, INamedTypeSymbol classSymbol, INamedTypeSymbol? declaringType) =>
        declaringType is null || SymbolEqualityComparer.Default.Equals(declaringType.OriginalDefinition, classSymbol.OriginalDefinition)
            ? ctx
            : ctx.SharedFor(DeclaringTypes.Key(declaringType));

    /// <summary>
    /// ZV0024: the generator reads rules from properties only. A <c>ValidationAttribute</c>
    /// subclass can widen its own <c>[AttributeUsage]</c>, so a rule can compile on a field, or
    /// on a constructor parameter such as a record's positional parameter written without the
    /// <c>property:</c> target, and would then be dropped with nothing to say so. Fields and
    /// constructor parameters are searched on every type a validator walks: the model, and each
    /// base type whose properties it validates. The same walk reports ZV0027 for the properties the
    /// validator cannot read, and skips a property every walking model's more-derived declaration
    /// hides, as <paramref name="construction"/> records. On a base type, a property that is only
    /// inaccessible is ZV0017's case, which names the model, so ZV0027 reports it only for a type
    /// that is itself a model. Both skip a type that is not declared in source, which the user
    /// cannot change and which has no location to report at. The type's step reports them, so
    /// each usage is reported once, issue #290.
    /// </summary>
    private static void ReportUnreadValidationAttributeDiagnostics(DiagnosticSink ctx, INamedTypeSymbol type, TypeConstruction construction, Compilation compilation)
    {
        if (!type.Locations.Any(l => l.IsInSource)) return;

        var checkedProperties = new HashSet<string>(construction.CheckedProperties, StringComparer.Ordinal);
        foreach (var member in type.GetMembers())
        {
            switch (member)
            {
                case IPropertySymbol property:
                    if (checkedProperties.Contains(property.Name))
                        ReportUnreadablePropertyAttributes(ctx, property, compilation, isBase: !construction.AsModel);
                    break;
                case IFieldSymbol field:
                    // [field: Rule] on an auto-property lands on the compiler's backing
                    // field, which is named after the property the user wrote.
                    ReportUnreadValidationAttributes(ctx, field, field.AssociatedSymbol?.Name ?? field.Name);
                    break;
                case IMethodSymbol { MethodKind: MethodKind.Constructor } constructor:
                    foreach (var parameter in constructor.Parameters)
                        ReportUnreadValidationAttributes(ctx, parameter, parameter.Name);
                    break;
            }
        }
    }

    private static void ReportUnreadValidationAttributes(DiagnosticSink ctx, ISymbol target, string targetName)
    {
        foreach (var attr in target.GetAttributes())
        {
            if (attr.AttributeClass is not { } attrClass || !CustomRules.DerivesFromValidationAttribute(attrClass))
                continue;

            ctx.Report(ZV0024,
                attr.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                    ?? target.Locations.FirstOrDefault(l => l.IsInSource)
                    ?? Location.None,
                attrClass.Name,
                targetName);
        }
    }

    /// <summary>
    /// Reports a model that gets no validator. ZV0025: the validator is a top-level class in its
    /// own file, so it cannot name a private, protected or private protected nested type, a type
    /// inside one, or a file-local type. ZV0029: the validator of a generic model redeclares the
    /// type parameters of the model and of every type containing it, so it cannot be declared when
    /// two of them share a name or one is named like the validator, issues #219 and #238, or like
    /// one of its members, #299. A model can hit both, and each names a change it needs, so both
    /// are reported rather than one hiding the other.
    /// ZV0031: another model's validator would take the same name, issue #220. It is checked only
    /// for a model that would otherwise get a validator, since the others take no name. Each
    /// model involved reports it, naming the others.
    /// Every other diagnostic describes how the validator would treat the type's rules; with no
    /// validator they are moot, and they run as usual once the type gets one. The companion
    /// generators leave the type out through the same checks, so these errors are the only ones
    /// the user sees for it.
    /// </summary>
    /// <returns>Whether the model was reported, in which case nothing is generated for it.</returns>
    private static bool ReportModelWithoutValidator(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        var reported = false;
        if (!GeneratedValidatorReach.CanReach(classSymbol, compilation))
        {
            ctx.Report(ZV0025,
                FindValidateAttributeLocation(classSymbol),
                classSymbol.ToDisplayString());
            reported = true;
        }

        if (GeneratedValidatorReach.UnsupportedTypeParameter(classSymbol, out var clash) is { } parameter)
        {
            ctx.Report(ZV0029,
                FindValidateAttributeLocation(classSymbol),
                classSymbol.ToDisplayString(),
                parameter.Name,
                clash switch
                {
                    TypeParameterClash.Repeated => "more than once along its containing types",
                    TypeParameterClash.ValidatorName =>
                        $"with the name of its generated validator '{GeneratedValidatorNames.ValidatorName(classSymbol)}'",
                    _ => "with a name the generated validator declares or reserves for its members",
                });
            reported = true;
        }

        if (!reported && GeneratedValidatorReach.ValidatorNameClashes(classSymbol, compilation) is { Count: > 0 } clashes)
        {
            ctx.Report(ZV0031,
                FindValidateAttributeLocation(classSymbol),
                classSymbol.ToDisplayString(),
                GeneratedValidatorNames.ValidatorName(classSymbol),
                string.Join(", ", clashes.Select(c => $"'{c.ToDisplayString()}'")));
            reported = true;
        }

        return reported;
    }

    private static Location FindValidateAttributeLocation(INamedTypeSymbol type)
    {
        foreach (var attr in type.GetAttributes())
        {
            if (string.Equals(attr.AttributeClass?.ToDisplayString(), ValidateAttributeFqn, StringComparison.Ordinal)
                && attr.ApplicationSyntaxReference is { } reference)
                return reference.GetSyntax().GetLocation();
        }
        return type.Locations.FirstOrDefault() ?? Location.None;
    }

    /// <summary>
    /// ZV0027: the generated validator reads a property as <c>instance.Prop</c>, which does not
    /// compile for a static property, an indexer, a property with no getter, or one whose getter
    /// the validator cannot access. <see cref="MemberWalker.GetMembersIncludingBase"/> leaves such
    /// a property out, and each rule or <c>[ValidateWith]</c> placed on it is reported here. On a
    /// base type, a property that is only inaccessible is ZV0017's case and is not reported again.
    /// </summary>
    private static void ReportUnreadablePropertyAttributes(
        DiagnosticSink ctx, IPropertySymbol property, Compilation compilation, bool isBase)
    {
        var reason = MemberWalker.GetUnreadableReason(property, compilation);
        if (reason == UnreadableReason.None) return;
        if (isBase && !MemberWalker.IsUnreadableByShape(reason)) return;

        foreach (var attr in property.GetAttributes())
        {
            if (attr.AttributeClass is not { } attrClass) continue;
            if (!CustomRules.DerivesFromValidationAttribute(attrClass)
                && !string.Equals(attrClass.ToDisplayString(), ValidateWithFqn, StringComparison.Ordinal))
                continue;

            ctx.Report(ZV0027,
                attr.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                    ?? property.Locations.FirstOrDefault(l => l.IsInSource)
                    ?? Location.None,
                attrClass.Name,
                property.Name,
                DescribeUnreadableReason(reason));
        }
    }

    private static string DescribeUnreadableReason(UnreadableReason reason) => reason switch
    {
        UnreadableReason.Static => "is static",
        UnreadableReason.Indexer => "is an indexer",
        UnreadableReason.NoGetter => "has no get accessor",
        UnreadableReason.Inaccessible => "is not accessible from the generated validator",
        _ => "has a get accessor the generated validator cannot access",
    };

    private static bool HasValidateAttribute(INamedTypeSymbol type)
    {
        foreach (var attr in type.GetAttributes())
        {
            if (string.Equals(attr.AttributeClass?.ToDisplayString(), ValidateAttributeFqn, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Rule attributes are <c>AllowMultiple</c>, which they have to be — <c>[Must(nameof(A))]</c>
    /// alongside <c>[Must(nameof(B))]</c> is meaningful, and so is the same check with different
    /// arguments. Repeating one with *identical* arguments is not: the rule runs twice and the
    /// same failure is reported twice. Only that exact-duplicate case is reported, as ZV0018, by
    /// the step of the type declaring <paramref name="prop"/>, so it is reported once.
    /// </summary>
    private static void ReportDuplicateRuleAttributes(DiagnosticSink ctx, IPropertySymbol prop)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attr in prop.GetAttributes())
        {
            var ns = attr.AttributeClass?.ContainingNamespace?.ToDisplayString();
            if (!string.Equals(ns, "ZeroAlloc.Validation", StringComparison.Ordinal)
                && !CustomRules.IsCustomRule(attr)) continue;

            if (seen.Add(DescribeAttribute(attr))) continue;

            ctx.Report(ZV0018,
                attr.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                    ?? prop.Locations.FirstOrDefault(),
                prop.Name,
                attr.AttributeClass?.Name);
        }
    }

    /// <summary>
    /// An attribute's identity for duplicate detection: its type plus every constructor and named
    /// argument, so the same check with different arguments is not mistaken for a repeat.
    /// </summary>
    private static string DescribeAttribute(AttributeData attr)
    {
        var sb = new System.Text.StringBuilder(attr.AttributeClass?.ToDisplayString());

        sb.Append('(');
        foreach (var arg in attr.ConstructorArguments)
            sb.Append(Describe(arg)).Append(',');
        sb.Append(')');

        // Named arguments are order-independent in source, so sort before comparing.
        var named = new List<string>();
        foreach (var arg in attr.NamedArguments)
            named.Add(arg.Key + "=" + Describe(arg.Value));
        named.Sort(StringComparer.Ordinal);

        for (int i = 0; i < named.Count; i++)
            sb.Append(named[i]).Append(';');

        return sb.ToString();
    }

    private static string Describe(TypedConstant value)
    {
        if (value.Kind == TypedConstantKind.Array)
        {
            var sb = new System.Text.StringBuilder("[");
            foreach (var element in value.Values)
                sb.Append(Describe(element)).Append(',');
            return sb.Append(']').ToString();
        }

        return value.IsNull
            ? "null"
            : System.Convert.ToString(value.Value, System.Globalization.CultureInfo.InvariantCulture) ?? "null";
    }

    /// <summary>
    /// ZV0017 for base members the generated validator cannot reach, and ZV0017, ZV0028 or ZV0030
    /// for the <c>When</c>, <c>Unless</c> and <c>[Must]</c> methods rules call. A static method is
    /// ZV0028 wherever it is declared, since widening it would not make it callable. An
    /// inaccessible instance method is ZV0028 on the model and ZV0017 on a base type, which may not
    /// be the author's to change. A call that does not compile otherwise is ZV0030. A usage
    /// declared on a <c>[Validate]</c> base type is left to that type's own generation when the
    /// call fails there too, so it is reported once and under one ID.
    /// </summary>
    private static void ReportInaccessibleBaseMemberDiagnostics(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        foreach (var member in MemberWalker.GetInaccessibleBaseMembers(classSymbol, compilation))
        {
            // A [Validate] base type that walks the member's declaring type reports it, as ZV0027
            // for its own properties or ZV0028 for its own methods.
            if (MethodReachability.IsReportedByBaseValidator(compilation, classSymbol, member.ContainingType))
                continue;

            // A static [CustomValidation] method is reported by ReportCustomValidationDiagnostics
            // as ZV0013 or ZV0028.
            if (member is IMethodSymbol { IsStatic: true })
                continue;

            // A member of a base type from a referenced assembly has no source location, so it is
            // reported at the model's [Validate] attribute.
            UsageSink(ctx, classSymbol, member.ContainingType).Report(ZV0017,
                member.Locations.FirstOrDefault(l => l.IsInSource) ?? FindValidateAttributeLocation(classSymbol),
                member.ContainingType?.ToDisplayString(),
                member.Name,
                classSymbol.ToDisplayString());
        }

        // A reachable property can still carry a rule that calls a method the validator cannot.
        foreach (var member in MemberWalker.GetMembersIncludingBase(classSymbol, compilation))
        {
            if (member is not IPropertySymbol prop) continue;
            var reportingBase = MethodReachability.FindReportingBaseValidator(compilation, classSymbol, prop.ContainingType);

            foreach (var call in RuleEmitter.GetUnreachableMethodCalls(compilation, classSymbol, prop))
            {
                // The base type's validator reports the call when it fails there too. A model that
                // declares its own member of that name can break a call that works from the base
                // type, and the rule it then drops is reported here.
                if (reportingBase is not null && FailsFrom(compilation, reportingBase, prop, in call)) continue;

                ReportUnreachableCall(UsageSink(ctx, classSymbol, prop.ContainingType), classSymbol, in call, prop, prop.Locations.FirstOrDefault());
            }
        }
    }

    private static bool FailsFrom(Compilation compilation, INamedTypeSymbol reportingBase, IPropertySymbol prop, in ResolvedMethodCall call)
    {
        foreach (var fromBase in RuleEmitter.GetUnreachableMethodCalls(compilation, reportingBase, prop))
        {
            if (fromBase.Attribute == call.Attribute
                && string.Equals(fromBase.Usage, call.Usage, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    /// <summary>
    /// ZV0013 for a <c>[CustomValidation]</c> method whose signature the validator cannot use, and
    /// otherwise ZV0028 when the method is static or, on the model itself, inaccessible. The
    /// signature is checked first, so a method gets one diagnostic. An inaccessible instance
    /// method on a base type is ZV0017's case, reported by
    /// <see cref="ReportInaccessibleBaseMemberDiagnostics"/>. A method declared on a base type is
    /// left to the generation of a <c>[Validate]</c> base type that walks it, as
    /// <see cref="MethodReachability.IsReportedByBaseValidator"/> decides, so it is reported once.
    /// An override that does not repeat the attribute inherits it, issue #240, and is judged as the
    /// method the attribute is written on, which shares its signature. When that declaration is
    /// itself out of reach it is already reported, as ZV0017 or by its own type, so the override
    /// adds nothing.
    /// A method on a base type from a referenced assembly is not reported, as for ZV0024 and ZV0027;
    /// an override declared in source that inherits the attribute from one is reported at the override.
    /// </summary>
    private static void ReportCustomValidationDiagnostics(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        // GetMembersIncludingBase leaves out inaccessible base members; the static ones among
        // them are reported here rather than as ZV0017.
        var candidates = MemberWalker.GetMembersIncludingBase(classSymbol, compilation)
            .Concat(MemberWalker.GetInaccessibleBaseMembers(classSymbol, compilation).Where(m => m is IMethodSymbol { IsStatic: true }));

        foreach (var member in candidates)
        {
            if (member is not IMethodSymbol method) continue;

            if (RuleEmitter.FindCustomValidationAttribute(method, out var declaration) is not { } attrData) continue;

            // A [Validate] base type that walks the type declaring the attributed method reports
            // it, as ZV0013 or ZV0028.
            if (MethodReachability.IsReportedByBaseValidator(compilation, classSymbol, declaration.ContainingType))
                continue;

            // A base type from a referenced assembly has no source location to report at and is
            // not the user's to change; its own generation, if it has one, reports the method.
            if (!method.ContainingType.Locations.Any(l => l.IsInSource))
                continue;

            // instance.Check<T>() cannot infer T, so a generic method is a signature error too.
            bool validSignature = !method.IsGenericMethod
                && method.Parameters.Length == 0
                && IsSupportedCustomValidationReturnType(method.ReturnType);

            var sink = UsageSink(ctx, classSymbol, declaration.ContainingType);
            if (!validSignature)
            {
                sink.Report(ZV0013,
                    attrData.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                        ?? member.Locations.FirstOrDefault(),
                    method.Name);
                continue;
            }

            var reach = MethodReachability.Classify(compilation, classSymbol, method);
            if (reach is MethodReach.Static or MethodReach.Inaccessible
                && (SymbolEqualityComparer.Default.Equals(declaration, method)
                    || MethodReachability.Classify(compilation, classSymbol, declaration) == MethodReach.Callable))
            {
                ReportZV0028(sink, classSymbol, attrData, method, method.Name, "[CustomValidation]", reach);
            }
        }
    }

    /// <summary>
    /// ZV0028: a <c>[CustomValidation]</c>, <c>[Must]</c>, <c>When</c>, <c>Unless</c> or
    /// <c>[SkipWhen]</c> method the generated validator cannot call as <c>instance.Method()</c>.
    /// Reported at the attribute, as <see cref="AttributeLocation"/> decides; the rule has already
    /// been left out of the generated code.
    /// </summary>
    private static void ReportZV0028(
        DiagnosticSink ctx, INamedTypeSymbol classSymbol, AttributeData attr, ISymbol target,
        string methodName, string usage, MethodReach reach)
    {
        ctx.Report(ZV0028,
            AttributeLocation(attr, target, classSymbol),
            methodName,
            usage,
            reach == MethodReach.Static ? "is static" : "is not accessible from it");
    }

    /// <summary>
    /// Reports a rule's call to a model method that the generated validator cannot make, which
    /// has already been left out of the generated code: ZV0017 when the method is inaccessible on
    /// a base type, ZV0030 when the call does not compile otherwise, and ZV0028 for
    /// a static or inaccessible method.
    /// ZV0017 is reported at <paramref name="fallbackLocation"/>, the rest at the attribute. A rule
    /// declared on a base type from a referenced assembly has neither in source, so each is then
    /// reported at <paramref name="classSymbol"/>'s <c>[Validate]</c> attribute: the build error is
    /// real, and the cause is usually the model declaring its own member of the method's name.
    /// The message names the method and the member the rule is on.
    /// </summary>
    private static void ReportUnreachableCall(
        DiagnosticSink ctx, INamedTypeSymbol classSymbol, in ResolvedMethodCall call, ISymbol target, Location? fallbackLocation)
    {
        switch (call.Resolution.Reach)
        {
            case MethodReach.Callable:
            case MethodReach.MissingFromInput:
                return;
            case MethodReach.InaccessibleOnBase:
                ctx.Report(ZV0017,
                    fallbackLocation is { IsInSource: true } ? fallbackLocation : FindValidateAttributeLocation(classSymbol),
                    call.Resolution.Method?.ContainingType?.ToDisplayString(),
                    call.MethodName,
                    classSymbol.ToDisplayString());
                return;
            case MethodReach.NotFound:
                ctx.Report(ZV0030,
                    AttributeLocation(call.Attribute, target, classSymbol),
                    call.MethodName,
                    call.Usage,
                    call.Resolution.Reason);
                return;
            default:
                ReportZV0028(ctx, classSymbol, call.Attribute, target, call.MethodName, call.Usage, call.Resolution.Reach);
                return;
        }
    }

    /// <summary>
    /// Where a usage of <paramref name="attr"/> on <paramref name="target"/> is reported: the
    /// attribute, else the target. An attribute read from a referenced assembly has neither in
    /// source, so the usage is reported at <paramref name="classSymbol"/>'s <c>[Validate]</c>
    /// attribute, which the user can open, rather than at no location.
    /// </summary>
    private static Location AttributeLocation(AttributeData attr, ISymbol target, INamedTypeSymbol classSymbol) =>
        attr.ApplicationSyntaxReference?.GetSyntax().GetLocation()
            ?? target.Locations.FirstOrDefault(l => l.IsInSource)
            ?? FindValidateAttributeLocation(classSymbol);

    /// <summary>
    /// ZV0028 or ZV0030 for a <c>[SkipWhen]</c> method the generated validator cannot call. The
    /// skip check is left out, so the model is always validated: an unusable skip condition fails
    /// the build rather than letting a model through unvalidated. A method inaccessible on a base
    /// type is ZV0028 too, not ZV0017: <c>[SkipWhen]</c> is read from the model only, so the usage
    /// is always the model author's to change, and what is dropped is the skip, not a rule.
    /// </summary>
    private static void ReportSkipWhenDiagnostics(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        if (RuleEmitter.ResolveSkipWhen(compilation, classSymbol) is not { } call) return;

        if (call.Resolution.Reach == MethodReach.InaccessibleOnBase)
        {
            ReportZV0028(ctx, classSymbol, call.Attribute, classSymbol, call.MethodName, call.Usage, MethodReach.Inaccessible);
            return;
        }
        ReportUnreachableCall(ctx, classSymbol, in call, classSymbol, AttributeLocation(call.Attribute, classSymbol, classSymbol));
    }

    /// <summary>
    /// ZV0032: a compiler warning on a call the generated validator makes for a rule, reported
    /// at the rule's attribute. The generated call carries a pragma for that warning, so the
    /// build fails, under <c>TreatWarningsAsErrors</c>, only if ZV0032 itself is not dealt with.
    /// A usage a <c>[Validate]</c> base type's validator also emits is reported by that
    /// validator when the call warns there too, so it is reported once.
    /// </summary>
    private static void ReportMirroredCallWarnings(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        if (MethodCallProbe.CallWarnings(compilation, classSymbol) is not { } warnings) return;

        foreach (var call in warnings.Warned)
        {
            var reportingBase = MethodReachability.FindReportingBaseValidator(compilation, classSymbol, call.Site.DeclaringType);
            var sink = UsageSink(ctx, classSymbol, call.Site.DeclaringType);
            foreach (var warning in call.Warnings)
            {
                if (reportingBase is not null && IsMirroredBy(compilation, reportingBase, call.Site, warning.Id)) continue;

                // An error the generated call would raise stays an error, so the build still fails.
                sink.ReportWithSeverity(ZV0032,
                    AttributeLocation(call.Site.Attribute, call.Site.Target, classSymbol),
                    warning.IsError ? DiagnosticSeverity.Error : DiagnosticSeverity.Warning,
                    call.Site.Text,
                    call.Site.Usage,
                    warning.Id,
                    warning.Message);
            }
        }
    }

    /// <summary>
    /// ZV0032 for a rule whose property is <c>[Obsolete(error: true)]</c>, from
    /// <see cref="RuleEmitter.ObsoleteErrorRules"/>. Pragma cannot suppress the CS0619 a read of
    /// it would raise, unlike CS0612 and CS0618, so the generated validator leaves the rule out
    /// entirely, and the compiler's own message for the read is reported here instead, as an
    /// error, at the rule's attribute. A usage a <c>[Validate]</c> base type's validator also
    /// emits is reported by that validator, so it is reported once.
    /// </summary>
    private static void ReportObsoleteErrorRuleReads(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        foreach (var (attr, prop, rawAccess, usage) in RuleEmitter.ObsoleteErrorRules(classSymbol, compilation))
        {
            if (MethodReachability.IsReportedByBaseValidator(compilation, classSymbol, prop.ContainingType)) continue;

            UsageSink(ctx, classSymbol, prop.ContainingType).ReportWithSeverity(ZV0032,
                AttributeLocation(attr, prop, classSymbol),
                DiagnosticSeverity.Error,
                rawAccess,
                usage,
                "CS0619",
                MethodCallProbe.ObsoleteErrorMessage(compilation, prop));
        }
    }

    /// <summary>
    /// ZV0032 for a nested or collection property that is <c>[Obsolete(error: true)]</c>, from
    /// <see cref="RuleEmitter.ObsoleteErrorNestedReads"/>, issue #267. Pragma cannot suppress the
    /// CS0619 the generated validator's read of it would raise, so the validator leaves its
    /// nested validation out, validator field and constructor parameter included, and the
    /// compiler's own message for the read is reported here instead, as an error, at the
    /// property: there is no rule attribute to report it at. A property declared on a
    /// <c>[Validate]</c> base type is reported by that type's validator, so it is reported once.
    /// </summary>
    private static void ReportObsoleteErrorNestedReads(DiagnosticSink ctx, INamedTypeSymbol classSymbol, Compilation compilation)
    {
        foreach (var (prop, rawAccess, usage) in RuleEmitter.ObsoleteErrorNestedReads(classSymbol, compilation))
        {
            if (MethodReachability.IsReportedByBaseValidator(compilation, classSymbol, prop.ContainingType)) continue;

            UsageSink(ctx, classSymbol, prop.ContainingType).ReportWithSeverity(ZV0032,
                prop.Locations.FirstOrDefault(l => l.IsInSource) ?? FindValidateAttributeLocation(classSymbol),
                DiagnosticSeverity.Error,
                rawAccess,
                usage,
                "CS0619",
                MethodCallProbe.ObsoleteErrorMessage(compilation, prop));
        }
    }

    private static bool IsMirroredBy(Compilation compilation, INamedTypeSymbol reportingBase, CallSite site, string warningId)
    {
        if (MethodCallProbe.CallWarnings(compilation, reportingBase) is not { } fromBase) return false;

        foreach (var call in fromBase.Warned)
        {
            if (!string.Equals(call.Site.Usage, site.Usage, StringComparison.Ordinal)
                || !SameApplication(call.Site.Attribute, site.Attribute))
                continue;
            foreach (var warning in call.Warnings)
            {
                if (string.Equals(warning.Id, warningId, StringComparison.Ordinal)) return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Whether two attribute instances are the same usage in source. A member of a constructed
    /// base type carries its own copies of the attributes, so they are compared by where they
    /// are written.
    /// </summary>
    private static bool SameApplication(AttributeData a, AttributeData b)
    {
        if (a == b) return true;
        var left = a.ApplicationSyntaxReference;
        var right = b.ApplicationSyntaxReference;
        return left is not null && right is not null
            && left.SyntaxTree == right.SyntaxTree
            && left.Span == right.Span;
    }

    /// <summary>
    /// Return types the generated validator can walk. <c>IEnumerable&lt;ValidationFailure&gt;</c>
    /// remains supported, but a method written with <c>yield</c> allocates its iterator state
    /// machine on every call even when it yields nothing, so an array or a span is accepted as the
    /// allocation-free alternative.
    /// </summary>
    private static bool IsSupportedCustomValidationReturnType(ITypeSymbol returnType)
    {
        var display = returnType.ToDisplayString();
        return string.Equals(display, "System.Collections.Generic.IEnumerable<ZeroAlloc.Validation.ValidationFailure>", StringComparison.Ordinal)
            || string.Equals(display, "ZeroAlloc.Validation.ValidationFailure[]", StringComparison.Ordinal)
            || string.Equals(display, "System.ReadOnlySpan<ZeroAlloc.Validation.ValidationFailure>", StringComparison.Ordinal);
    }

    private static AttributeData? FindValidateWithAttribute(IPropertySymbol prop)
    {
        foreach (var attr in prop.GetAttributes())
        {
            if (string.Equals(attr.AttributeClass?.ToDisplayString(), ValidateWithFqn, StringComparison.Ordinal))
                return attr;
        }
        return null;
    }

    /// <summary>
    /// ZV0011: <c>[ValidateWith]</c> on a property whose type already gets a generated validator.
    /// A <c>[Validate]</c> type that gets none, ZV0025 or ZV0029, is not reported: there is no
    /// auto-generated validator to switch to, so <c>[ValidateWith]</c> is the way to validate it.
    /// </summary>
    private static void ReportZV0011IfApplicable(
        DiagnosticSink ctx,
        IPropertySymbol prop,
        ISymbol member,
        AttributeData validateWithAttr,
        Compilation compilation)
    {
        if (prop.Type is not INamedTypeSymbol propNamed) return;
        if (!GeneratedValidatorReach.HasGeneratedValidator(propNamed, compilation)) return;

        foreach (var a in propNamed.GetAttributes())
        {
            if (string.Equals(a.AttributeClass?.ToDisplayString(), ValidateAttributeFqn, StringComparison.Ordinal))
            {
                ctx.Report(ZV0011,
                    validateWithAttr.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                        ?? member.Locations.FirstOrDefault(),
                    prop.Name, prop.Type.Name);
                return;
            }
        }
    }

    private static void ReportZV0012IfApplicable(
        DiagnosticSink ctx,
        IPropertySymbol prop,
        ISymbol member,
        AttributeData validateWithAttr,
        Compilation compilation)
    {
        var specifiedType = validateWithAttr.ConstructorArguments.Length > 0
            ? validateWithAttr.ConstructorArguments[0].Value as INamedTypeSymbol
            : null;

        if (specifiedType is null) return;

        // The model's own validator generated in this compilation is an error type here, since
        // generator output is invisible to generators, so its base type cannot be checked. It is
        // a ValidatorFor of the right model by construction, and the property takes the
        // auto-composed path; ZV0011 already reports the redundant attribute, issue #246.
        if (ValidatorDependencies.GeneratedValidatorNamedBy(prop, specifiedType, compilation) is not null) return;

        ITypeSymbol expectedModelType = RuleEmitter.GetCollectionElementTypePublic(prop) ?? prop.Type;

        if (!ImplementsValidatorFor(specifiedType, expectedModelType))
        {
            ctx.Report(ZV0012,
                validateWithAttr.ApplicationSyntaxReference?.GetSyntax().GetLocation()
                    ?? member.Locations.FirstOrDefault(),
                specifiedType.Name, prop.Name, expectedModelType.Name);
        }
    }

    private static bool ImplementsValidatorFor(INamedTypeSymbol specifiedType, ITypeSymbol expectedModelType)
    {
        var current = specifiedType.BaseType;
        while (current is not null)
        {
            if (current.IsGenericType
                && string.Equals(current.OriginalDefinition.ToDisplayString(),
                    "ZeroAlloc.Validation.ValidatorFor<T>", StringComparison.Ordinal)
                && current.TypeArguments.Length == 1
                && SymbolEqualityComparer.Default.Equals(current.TypeArguments[0], expectedModelType))
            {
                return true;
            }
            current = current.BaseType;
        }
        return false;
    }
}
