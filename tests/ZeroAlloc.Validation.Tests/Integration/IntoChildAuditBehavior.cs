#pragma warning disable MA0069 // Non-constant static field used for [ThreadStatic] test observability
using ZeroAlloc.Pipeline;
using ZeroAlloc.Validation;

namespace ZeroAlloc.Validation.Tests.Integration;

/// <summary>
/// Counts the validations of <see cref="IntoAuditedChild"/>. The child keeps the base
/// <c>ValidateInto</c>, which calls <c>Validate</c>, so the behavior runs when it is nested too.
/// </summary>
[PipelineBehavior(Order = 0, AppliesTo = typeof(IntoAuditedChild))]
public class IntoChildAuditBehavior : IPipelineBehavior
{
    [System.ThreadStatic]
    public static int Calls;

    public static ValidationResult Handle<TModel, TState>(TModel instance, TState state, System.Func<TModel, TState, ValidationResult> next)
    {
        Calls++;
        return next(instance, state);
    }
}
