namespace ZeroAlloc.Validation;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false)]
public sealed class ValidateAttribute : Attribute
{
    public bool StopOnFirstFailure { get; set; }

    /// <summary>
    /// Generate a static <c>Default</c> property that creates a shared validator on first access.
    /// Requires a parameterless validator and C# 14 or later. Concurrent first reads can create
    /// separate instances. Disabled by default.
    /// </summary>
    public bool GenerateDefault { get; set; }

    /// <summary>
    /// When <see langword="true"/> (the default), rules declared on base types are emitted into
    /// this type's generated validator, base-most first. Set to <see langword="false"/> to validate
    /// only the members declared directly on this type.
    /// </summary>
    public bool IncludeBaseProperties { get; set; } = true;
}
