namespace ZeroAlloc.Validation;

public abstract partial class ValidatorFor<T> : IModelValidator
{
    public abstract ValidationResult Validate(T instance);

    // Default: wraps sync Validate in a completed ValueTask.
    // Overridden by the generator when async pipeline behaviors are present, and for a model
    // with asynchronous rules, AsyncValidationAttribute<T>, whose sync Validate then throws.
    public virtual global::System.Threading.Tasks.ValueTask<ValidationResult> ValidateAsync(
        T instance,
        global::System.Threading.CancellationToken ct = default)
        => global::System.Threading.Tasks.ValueTask.FromResult(Validate(instance));

    /// <summary>
    /// Validates <paramref name="instance"/> and adds its failures to <paramref name="buffer"/>,
    /// with property names relative to <paramref name="instance"/>. Infrastructure for generated
    /// validators: a generated parent calls it for each nested member and collection item, then
    /// prefixes the added failures, so no result array is built per child. The default calls
    /// <see cref="Validate"/> and adds its failures unchanged, so a hand-written validator needs no
    /// override; a generated validator overrides it to write into the buffer directly.
    /// </summary>
    [global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
    public virtual void ValidateInto(T instance, ref global::ZeroAlloc.Validation.Internal.FailureBuffer buffer)
    {
        var result = Validate(instance);
        foreach (ref readonly var f in result.Failures)
            buffer.Add(in f);
    }

    Type IModelValidator.ModelType => typeof(T);

    // Implemented explicitly, so no generated or hand-written validator changes. A value-type
    // model arrives boxed and is unboxed here, without allocating.
    global::System.Threading.Tasks.ValueTask<ValidationResult> IModelValidator.ValidateAsync(
        object instance,
        global::System.Threading.CancellationToken ct)
        => ValidateAsync((T)instance, ct);
}
