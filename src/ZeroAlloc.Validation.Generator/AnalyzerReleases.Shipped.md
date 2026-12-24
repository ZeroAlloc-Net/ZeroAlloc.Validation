; Shipped analyzer releases.
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 1.1.2

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|---------------------------------------------
ZV0011  | ZeroAlloc.Validation | Warning  | Redundant [ValidateWith] attribute
ZV0012  | ZeroAlloc.Validation | Error    | Invalid [ValidateWith] validator type
ZV0013  | ZeroAlloc.Validation | Error    | Invalid [CustomValidation] method signature
ZV0015  | ZeroAlloc.Validation | Error    | Duplicate pipeline behavior Order

## Release 1.4.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|-----------------------------------
ZV0014  | ZeroAlloc.Validation | Warning  | [Validate] on non-readonly struct

## Release 1.5.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|-----------------------------------------------------
ZV0016  | ZeroAlloc.Validation | Warning  | Multi-property value-object can't be auto-unwrapped

## Release 1.5.7

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|-----------------------------------------------------------------------
ZV0017  | ZeroAlloc.Validation | Warning  | Validation rules depending on an inaccessible base member are ignored

## Release 1.7.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------
ZV0018  | ZeroAlloc.Validation | Warning  | Duplicate validation attribute

## Release 2.0.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------------------------------------------------------
ZV0019  | ZeroAlloc.Validation | Error    | Invalid ZeroAllocGeneratedAccessibility value
ZV0020  | ZeroAlloc.Validation | Error    | ValidationAttribute subclass the generator cannot emit
ZV0021  | ZeroAlloc.Validation | Error    | Custom rule value type does not match the property type
ZV0022  | ZeroAlloc.Validation | Warning  | Unknown placeholder in a custom rule message
ZV0023  | ZeroAlloc.Validation | Error    | Custom rule attribute not accessible from the generated validator
ZV0024  | ZeroAlloc.Validation | Error    | Validation attribute applied where the generator does not read it
ZV0025  | ZeroAlloc.Validation | Error    | [Validate] type not accessible from the generated validator
ZV0026  | ZeroAlloc.Validation | Warning  | [RuleMessage] on a class that is not a custom rule
ZV0027  | ZeroAlloc.Validation | Error    | Validation attribute applied to a property the generated validator cannot read
ZV0028  | ZeroAlloc.Validation | Error    | Validation method the generated validator cannot call
ZV0029  | ZeroAlloc.Validation | Error    | [Validate] on a generic type
ZV0030  | ZeroAlloc.Validation | Error    | Validation method call that does not compile
ZV0031  | ZeroAlloc.Validation | Error    | Two [Validate] models whose validators would have the same name
ZV0032  | ZeroAlloc.Validation | Warning  | Validation call that raises a compiler warning in the generated validator

## Release 2.0.3

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------------------------------------------------------
ZV0033  | ZeroAlloc.Validation | Error    | Numeric comparison rule on a type that is not a number

## Release 2.1.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------------------------------------------------------
ZV0034  | ZeroAlloc.Validation | Error    | Options validation of a model with asynchronous rules
ZV0035  | ZeroAlloc.Validation | Warning  | [PipelineBehavior] type that does not implement IPipelineBehavior
ZV0036  | ZeroAlloc.Validation | Error    | Built-in rule on a value whose type is a type parameter
ZV0037  | ZeroAlloc.Validation | Error    | Nested model that nests its model inside itself without end
ZV0038  | ZeroAlloc.Validation | Warning  | Pipeline behavior applied to a closed form of a generic model

## Release 2.3.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------------------------------------------------------
ZV0039  | ZeroAlloc.Validation | Error    | [IsInEnum] on a value that is not an enum

## Release 2.4.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------------------------------------------------------
ZV0040  | ZeroAlloc.Validation | Error    | Length rule on a value it cannot measure

## Release 3.0.0

### Changed Rules

Rule ID | New Category | New Severity | Old Category | Old Severity | Notes
--------|--------------|--------------|--------------|--------------|-------
ZV0035  | ZeroAlloc.Validation | Error | ZeroAlloc.Validation | Warning | [PipelineBehavior] type that does not implement IPipelineBehavior; promoted to an error, ZeroAlloc-Net/.github#48

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------------------------------------------------------
ZV0041  | ZeroAlloc.Validation | Error    | Pipeline behavior without a Handle method of the validation shape

## Release 3.1.0

### New Rules

Rule ID | Category             | Severity | Notes
--------|----------------------|----------|--------------------------------------------------------------------------------
ZV0042  | ZeroAlloc.Validation | Error    | GenerateDefault requires a parameterless validator
