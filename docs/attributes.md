---
id: attributes
title: Attribute Reference
slug: /docs/attributes
description: Complete reference for all built-in validation attributes in ZeroAlloc.Validation.
sidebar_position: 2
---

All validation attributes live in the `ZeroAlloc.Validation` namespace and inherit from `ValidationAttribute`. Every attribute exposes these shared properties: `Message` (override default error text), `ErrorCode` (machine-readable code), `Severity` (default `Error`), `When` (method name — run rule only when this returns `true`), `Unless` (method name — run rule only when this returns `false`).

## String attributes

| Attribute | Description | Default error message |
|---|---|---|
| `[NotEmpty]` | Must not be null or empty | `PropertyName must not be empty.` |
| `[Empty]` | Must be null or empty | `PropertyName must be empty.` |
| `[MaxLength(n)]` | Length ≤ n in UTF-16 code units, null ignored | `PropertyName must not exceed n characters.` |
| `[MinLength(n)]` | Length ≥ n in UTF-16 code units, null ignored | `PropertyName must be at least n characters.` |
| `[Length(min,max)]` | min ≤ length ≤ max in UTF-16 code units, null ignored | `PropertyName must be between min and max characters.` |
| `[Matches(pattern)]` | Must match regex pattern, null ignored | `PropertyName does not match the required pattern.` |
| `[EmailAddress]` | Must be a valid email address, null ignored | `PropertyName must be a valid email address.` |

> **Length rules and null.** `[MinLength]`, `[MaxLength]` and `[Length]` constrain the length of a value that is present; they report nothing for `null`. Whether a missing value is acceptable is `[NotEmpty]`'s or `[NotNull]`'s decision, so the two compose without reporting the same problem twice:
>
> ```csharp
> [NotEmpty]              // null or empty -> one failure
> [MinLength(3)]          // only applies once a value is present
> public string? Tenant { get; init; }
> ```
>
> A length rule on its own therefore treats `null` as valid. Add `[NotEmpty]` or `[NotNull]` when a missing value should be rejected.

> **What a length counts.** By default the length rules compare `string.Length`, which counts UTF-16 code units. A character outside the Basic Multilingual Plane, such as an emoji or many CJK extension characters, is one character but two code units, so `"😀😀"` has length 4 and fails `[MaxLength(2)]`. That matches `System.ComponentModel.DataAnnotations` and SQL Server's `nvarchar(n)`. To count code points instead, as JSON Schema's `minLength` and `maxLength` and PostgreSQL's `varchar(n)` in a UTF-8 database do, set `Unit`:
>
> ```csharp
> [MaxLength(2, Unit = TextLengthUnit.CodePoints)]   // "😀😀" passes, "😀😀😀" fails
> public string? Nickname { get; init; }
> ```
>
> A surrogate pair counts as one code point, and so does a lone surrogate. A combining sequence such as `e` followed by U+0301 is still two code points; the rules do not count grapheme clusters. `TextLengthUnit.CodePoints` applies to a `string` only, or a single-property value object over one, and is reported as [ZV0040](diagnostics.md#zv0040) on anything else. It does not allocate, and a string well inside or well beyond the limit is decided on its `Length` alone, so it costs a count only when its length is between the limit and twice the limit.
>
> The length rules also accept an array, or any type with a numeric `Length` property or field the validator can read. On a collection without a `Length`, such as `List<T>`, `ICollection<T>`, `IReadOnlyCollection<T>`, `HashSet<T>` or `Dictionary<TKey, TValue>`, they compare its `Count`, the number of items, as `[NotEmpty]` checks a collection for none. A plain `IEnumerable<T>` has no `Count`, and the rules do not enumerate it, so it is reported as [ZV0040](diagnostics.md#zv0040), like any other type without a `Length`.
>
> On a collection, an array included, the default message counts items instead of characters: `Tags must contain at most 5 items.`, `Tags must contain at least 1 item.`, `Tags must contain between 1 and 5 items.` A string and a `char[]` keep characters.

> **Format rules and null.** `[EmailAddress]` and `[Matches]` follow the same split: they check a
> string that is present and report nothing for `null`. An empty string is a value, so it is still
> checked: `[EmailAddress]` rejects `""`, and `[Matches]` rejects it unless the pattern matches the
> empty string. An optional field needs no `When` guard, and a required one pairs the rule with
> `[NotEmpty]`, which reports a `null` once:
>
> ```csharp
> [EmailAddress]          // null passes; "" and "not-an-email" fail
> public string? BackupEmail { get; init; }
>
> [NotEmpty]              // null or empty -> "Email must not be empty."
> [EmailAddress]          // only applies once a value is present
> public string? Email { get; init; }
> ```
>
> Up to 2.0.2 `[EmailAddress]` rejected `null`, and `[Matches]` matched it as `""`, so whether it
> passed depended on the pattern: `[Matches(@"^\d+$")]` rejected it and `[Matches(".*")]`
> accepted it. If you relied on either rule to reject `null`, add `[NotEmpty]` or `[NotNull]`.

```csharp
[Validate]
public class ContactForm
{
    [NotEmpty][MaxLength(100)]         public string Name    { get; set; } = "";
    [NotEmpty][EmailAddress]           public string Email   { get; set; } = "";
    [Matches(@"^\+?[0-9\s\-()]+$")]    public string Phone   { get; set; } = "";
}
```

> **Note:** `[NotEmpty]` checks `string.IsNullOrEmpty()` — it rejects `null` and `""` but accepts whitespace-only strings such as `"   "`.

## Numeric and comparison attributes

| Attribute | Description | Default error message |
|---|---|---|
| `[GreaterThan(value)]` | > value, null ignored | `PropertyName must be greater than value.` |
| `[GreaterThanOrEqualTo(value)]` | ≥ value, null ignored | `PropertyName must be greater than or equal to value.` |
| `[LessThan(value)]` | < value, null ignored | `PropertyName must be less than value.` |
| `[LessThanOrEqualTo(value)]` | ≤ value, null ignored | `PropertyName must be less than or equal to value.` |
| `[InclusiveBetween(min, max)]` | min ≤ x ≤ max, null ignored | `PropertyName must be between min and max.` |
| `[ExclusiveBetween(min, max)]` | min < x < max, null ignored | `PropertyName must be exclusively between min and max.` |
| `[Equal(value)]` | == value, null ignored | `PropertyName must equal value.` |
| `[NotEqual(value)]` | != value, null ignored | `PropertyName must not equal value.` |
| `[PrecisionScale(p, s)]` | At most `p` total digits, `s` after decimal, null ignored | `PropertyName must not exceed p digits total with s decimal places.` |

> **Comparison rules and null.** The rules above constrain a value that is present; they report
> nothing for `null`, on a nullable number such as `int?` or `decimal?`, a nullable enum, or a
> string compared with `[Equal("text")]`. Whether a missing value is acceptable is `[NotNull]`'s
> decision, the same split the length rules follow, so the two compose without reporting the
> same problem twice:
>
> ```csharp
> [NotNull]               // null -> one failure, "Quantity must not be null."
> [GreaterThan(0)]        // only applies once a value is present
> public int? Quantity { get; init; }
> ```
>
> Up to 2.0.1 these rules read a null `Nullable<T>` as `0`, so `[GreaterThan(0)]` rejected a
> missing value while `[LessThan(5)]` accepted it. If you relied on a comparison rule to reject
> null, add `[NotNull]`.

> **Comparison rules and NaN.** `NaN` is not greater than, less than or between anything, so
> `[GreaterThan]`, `[GreaterThanOrEqualTo]`, `[LessThan]`, `[LessThanOrEqualTo]`,
> `[InclusiveBetween]` and `[ExclusiveBetween]` reject `double.NaN` and `float.NaN`, on a
> `double?` or `float?` too once it has a value. Up to 2.3.4 they accepted it.
> `[Equal]` already rejected `NaN`, and `[NotEqual]` accepts it, as `NaN != x` holds.

> **Comparison rules compare numbers.** Their bounds are `double` arguments, and the value is
> compared as `Convert.ToDouble(value)`. Use them on numbers, `decimal`, enums and their nullable
> forms. On a type the conversion cannot handle, such as `DateTime`, `DateOnly`, `TimeOnly`,
> `TimeSpan` or `Guid`, the build fails with [ZV0033](diagnostics.md#zv0033); compare such a value
> with `[Must]` or a [custom rule](custom-validation.md). `[Equal("text")]` and
> `[NotEqual("text")]` compare strings.

```csharp
[Validate]
public class OrderLine
{
    [GreaterThan(0)]                public decimal UnitPrice { get; set; }
    [InclusiveBetween(1, 1000)]     public int     Quantity  { get; set; }
    [PrecisionScale(10, 2)]         public decimal Discount  { get; set; }
}
```

## Null and existence attributes

| Attribute | Description | Default error message |
|---|---|---|
| `[NotNull]` | Must not be null; also triggers nested validation when the property type carries `[Validate]` | `PropertyName must not be null.` |
| `[Null]` | Must be null | `PropertyName must be null.` |

```csharp
[Validate]
public class Order
{
    [NotNull] public Address? ShippingAddress { get; set; }
    [Null]    public string?  DeletedAt       { get; set; }
}
```

## Enum attributes

| Attribute | Description | Default error message |
|---|---|---|
| `[IsEnumName(typeof(TEnum))]` | String property — value must be a defined name in the specified enum type. A null string passes; add `[NotNull]` to reject it | `PropertyName is not a valid enum name.` |
| `[IsInEnum]` | Enum-typed property — value must be a defined member of its own enum type. On a nullable enum, null passes; add `[NotNull]` to reject it. On a type that is not an enum it is a build error, [ZV0039](diagnostics.md#zv0039) | `PropertyName is not a valid value.` |

```csharp
[Validate]
public class SetStatusRequest
{
    [IsInEnum]                          public OrderStatus Status   { get; set; }
    [IsEnumName(typeof(OrderStatus))]   public string      StatusId { get; set; } = "";
}
```

## Behaviour modifiers (on properties)

| Attribute | Description |
|---|---|
| `[StopOnFirstFailure]` | Stop checking further rules on this property after the first failure |
| `[ValidateWith(typeof(TValidator))]` | Use a specific validator for a nested object or collection element |

```csharp
[Validate]
public class CreateUser
{
    [StopOnFirstFailure]
    [NotEmpty][MinLength(3)][MaxLength(50)]
    public string Username { get; set; } = "";
}
```

```csharp
// Use an explicit validator for a nested type
[Validate]
public class Order
{
    [NotNull]
    [ValidateWith(typeof(AddressValidator))]
    public ExternalAddress? ShippingAddress { get; set; }
}
```

## Model-level attributes (on class)

| Attribute | Description |
|---|---|
| `[Validate]` | Marks the class for source generation. Set `GenerateDefault = true` to [share a parameterless validator](./getting-started.md#reuse-a-validator) through its static `Default` property. Set `StopOnFirstFailure = true` to stop after the first failing property across the entire model. Rules declared on base types are included by default; set `IncludeBaseProperties = false` to validate only the members declared on this type. See [Inheritance](./advanced.md#inheritance--rules-declared-on-base-types). |
| `[SkipWhen(nameof(Method))]` | Skip all validation when the named instance method (no parameters, returning `bool`) returns `true` |

## Custom rule attributes

| Attribute | Target | Description |
|---|---|---|
| `[Must(nameof(Method))]` | Property | Run an instance method `bool MethodName(TPropType value)` on the model; fails if it returns `false` |
| `[CustomValidation]` | Method | Mark an instance method `IEnumerable<ValidationFailure> Method()` (no parameters) to run after all property rules |

```csharp
[Validate]
public class PasswordChange
{
    [NotEmpty]
    public string NewPassword { get; set; } = "";

    [NotEmpty]
    [Must(nameof(MatchesNew))]
    public string ConfirmPassword { get; set; } = "";

    // [Must] — called as instance.MatchesNew(value)
    public bool MatchesNew(string value) => value == NewPassword;

    // [CustomValidation] — called as instance.ValidateStrength()
    [CustomValidation]
    public IEnumerable<ValidationFailure> ValidateStrength()
    {
        if (NewPassword.Length < 8)
            yield return new ValidationFailure
            {
                PropertyName = nameof(NewPassword),
                ErrorMessage = "Password must be at least 8 characters."
            };
    }
}
```

## Shared attribute properties

All rule attributes (`[NotEmpty]`, `[GreaterThan]`, etc.) inherit from `ValidationAttribute` and expose:

```csharp
public abstract class ValidationAttribute : Attribute
{
    public string?   Message   { get; set; }  // override default error text
    public string?   ErrorCode { get; set; }  // machine-readable code
    public Severity  Severity  { get; set; }  // Error (default), Warning, Info
    public string?   When      { get; set; }  // run only when named method returns true
    public string?   Unless    { get; set; }  // run only when named method returns false
}
```

```csharp
[GreaterThan(0, Message = "Amount must be positive.", ErrorCode = "AMOUNT_POS", Severity = Severity.Error)]
public decimal Amount { get; set; }
```

> **Note:** `[CustomValidation]` and `[StopOnFirstFailure]` inherit directly from `System.Attribute`, not from `ValidationAttribute`. They do not support the `Message`, `When`, `Unless`, `ErrorCode`, or `Severity` shared properties.
