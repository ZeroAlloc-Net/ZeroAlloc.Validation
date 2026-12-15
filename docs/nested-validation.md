---
id: nested-validation
title: Nested Validation
slug: /docs/nested-validation
description: Automatically validate nested objects and override the validator with [ValidateWith].
sidebar_position: 3
---

# Nested Validation

ZeroAlloc.Validation supports automatic validation of nested objects. When a property's type is itself decorated with `[Validate]`, the source generator wires up the nested validator at compile time — no runtime reflection required.

## Automatic nested validation

Nested validation is triggered when a property's type carries `[Validate]`. The generator detects this, declares a private readonly field for the nested validator, and injects it through the outer validator's constructor as `ValidatorFor<Address>`. `[NotNull]` is commonly added alongside for nullable properties, but it is not the trigger — the presence of `[Validate]` on the property's type is what drives code generation.

```csharp
[Validate]
public class Order
{
    [NotEmpty]
    public string Reference { get; set; } = "";

    [NotNull]
    public Address? ShippingAddress { get; set; }
}

[Validate]
public class Address
{
    [NotEmpty] public string Street     { get; set; } = "";
    [NotEmpty] public string City       { get; set; } = "";
    [NotEmpty] public string PostalCode { get; set; } = "";
}
```

The generator emits code equivalent to:

```csharp
public sealed class OrderValidator : ValidatorFor<Order>
{
    private readonly ValidatorFor<Address> _shippingAddressValidator;

    public OrderValidator(ValidatorFor<Address> shippingAddressValidator)
    {
        _shippingAddressValidator = shippingAddressValidator;
    }

    public override ValidationResult Validate(Order instance)
    {
        // ... direct property rules ...

        if (instance.ShippingAddress is not null)
        {
            int _n = _buf.Count;
            _shippingAddressValidator.ValidateInto(instance.ShippingAddress, ref _buf);
            if (_buf.Count > _n) _buf.PrefixFrom(_n, "ShippingAddress");
        }

        // ...
    }

    // The same rules again, adding to the caller's buffer, for when Order is itself nested.
    public override void ValidateInto(Order instance, ref FailureBuffer buffer) { /* ... */ }
}
```

The nested validator is always injected via constructor — the generator never uses `new AddressValidator()` directly.

The constructor takes the nested validator as `ValidatorFor<Address>`, the abstract base every generated validator derives from and the service type `AddZeroAllocValidators()` registers it under. A container therefore resolves it with no extra registration, and you can pass the generated `AddressValidator` directly, or any other `ValidatorFor<Address>`, such as a test double. Before 2.0 the parameter was the concrete `AddressValidator`; see [Migrating to v2](./migrating-to-v2.md).

Each nested validator's field and constructor parameter are named after the property in camel case, `shippingAddressValidator` for `ShippingAddress`. Two properties whose names differ only in the case of the first letter, such as `Address` and `address`, would get the same name, so the later one in declaration order takes the first free numeric suffix: `addressValidator` and `address2Validator`. Every other model keeps the plain names.

## Generic models

A validator composes a nested model by the type the property statically has, and nothing else:

| Property | Composed? | Constructor parameter |
|---|---|---|
| `Line<TItem> Line` in `Page<TItem>` | yes | `ValidatorFor<Line<TItem>>` |
| `List<Line<TItem>> Lines` | yes, element by element | `ValidatorFor<Line<TItem>>` |
| `Page<Order> Page` in a non-generic `OrderPage` | yes | `ValidatorFor<Page<Order>>` |
| `TItem Item`, `List<TItem> Items`, with `TItem` unconstrained or constrained to a type without `[Validate]` | **no**, rules only | none |
| `TItem Item` with `where TItem : Address`, a `[Validate]` class | yes, as `Address` | `ValidatorFor<Address>`, as for a property declared `Address` |

A bare type parameter is not validated with whatever `ValidatorFor<TItem>` a container happens
to hold: whether the property is validated would then depend on what else is registered.
Constrain it to a `[Validate]` class, or validate it with `[ValidateWith]` or `[Must]`.

`PageValidator<TItem>` is public exactly when `Page<TItem>` and `Line<TItem>` are.
`OrderPageValidator` is internal when it takes `ValidatorFor<Page<InternalOrder>>`.

A property whose closing grows on every round of nesting, such as `Node<Node<T>>` inside
`Node<T>`, would need an endless chain of validators. It fails the build with
[ZV0037](diagnostics.md#zv0037) and is not composed. `Node<T>? Parent` inside `Node<T>` is the
same closing again, and is composed as for a non-generic model.

## Failure path prefixing

The nested validator adds its failures straight to the outer validator's buffer through `ValidateInto`, under paths relative to the nested object. The outer validator then prefixes the failures that call added with the parent property name and a dot, or with the property name and index for a collection item. A failure on `Street` inside `ShippingAddress` surfaces as `"ShippingAddress.Street"`, and one on `Sku` in the third line as `"Lines[2].Sku"`. No result array is built per nested object, and a path string is built only for a failure.

`ValidateInto` is infrastructure for generated code and hidden from IntelliSense. A hand-written `ValidatorFor<T>`, such as one used with `[ValidateWith]`, does not need to override it: the default calls `Validate` and adds its failures, which costs one result array per call that fails. A generated validator with synchronous pipeline behaviors keeps that default too, so its behaviors still run when it is nested. `ValidateAsync` validates nested objects through `ValidateAsync` and merges their results, as before.

```csharp
// Without DI — pass nested validator manually
var validator = new OrderValidator(new AddressValidator());

var order = new Order
{
    Reference = "ORD-001",
    ShippingAddress = new Address { Street = "", City = "London", PostalCode = "" }
};

var result = validator.Validate(order);
foreach (ref readonly var f in result.Failures)
{
    Console.WriteLine($"{f.PropertyName}: {f.ErrorMessage}");
}
// Output:
// ShippingAddress.Street: Street must not be empty.
// ShippingAddress.PostalCode: PostalCode must not be empty.
```

## `[ValidateWith]` override

For property types that do not carry `[Validate]` — such as third-party or framework types — use `[ValidateWith]` to supply an explicit validator class. The specified type must extend `ValidatorFor<T>` where `T` is the property's declared type.

```csharp
public class ExternalAddress { ... }  // no [Validate]

public class MyAddressValidator : ValidatorFor<ExternalAddress>
{
    public override ValidationResult Validate(ExternalAddress instance)
    {
        // ... apply your rules ...
        return new ValidationResult([]); // return failures if any, or an empty result for success
    }
}

[Validate]
public class Order
{
    [NotNull]
    [ValidateWith(typeof(MyAddressValidator))]
    public ExternalAddress? ShippingAddress { get; set; }
}
```

The outer validator's constructor takes a `[ValidateWith]` validator by its own type, `MyAddressValidator` here, not as `ValidatorFor<ExternalAddress>`: the attribute names exactly one validator, and two properties of the same type can name different ones. `AddZeroAllocValidators()` registers it by that type as a singleton, unless it is abstract, so it must not depend on scoped services.

> **Note:** Using `[ValidateWith]` on a property whose type already carries `[Validate]` produces a **ZV0011** compiler warning. The auto-generated validator is used by default; `[ValidateWith]` should only be needed for types you do not control.

`[ValidateWith]` is in the `ZeroAlloc.Validation` namespace. It accepts a `Type` constructor argument:

```csharp
[ValidateWith(typeof(MyAddressValidator))]
```

## Null-safety

Nested validation is skipped automatically when the property value is `null`. The generated code wraps the nested validator call in a null check:

```csharp
if (instance.ShippingAddress is not null)
{
    int _n = _buf.Count;
    _shippingAddressValidator.ValidateInto(instance.ShippingAddress, ref _buf);
    if (_buf.Count > _n) _buf.PrefixFrom(_n, "ShippingAddress");
}
```

When `[NotNull]` is also present, the null-check failure is added to the buffer independently — the nested call is still guarded and skipped when null, so no `NullReferenceException` can occur.

## Validation flow

```mermaid
flowchart TD
    A[OrderValidator.Validate] --> B[Validate Reference]
    B --> C{ShippingAddress null?}
    C -- yes --> D[Add NotNull failure]
    C -- no --> E[AddressValidator.ValidateInto adds to the outer buffer]
    E --> F[Prefix the added failures with 'ShippingAddress.']
    F --> G[Continue with the next member]
    D --> H[Return ValidationResult]
    G --> H
```

## DI registration

Because the nested validator is constructor-injected, it integrates naturally with dependency injection. `AddZeroAllocValidators()` from [`ZeroAlloc.Validation.Inject`](./inject.md) registers every generated validator as `ValidatorFor<T>`, which is exactly what a composed validator's constructor asks for, plus every `[ValidateWith]` validator by its own type, so the container builds the full graph with no extra registrations:

```csharp
services.AddZeroAllocValidators();

var orderValidator = provider.GetRequiredService<ValidatorFor<Order>>(); // gets its ValidatorFor<Address>
```

A nested model declared in a referenced assembly is registered too, as long as its generated validator is accessible from the assembly calling `AddZeroAllocValidators()`. An internal one is left to that assembly's own registration. A closing of a generic model is registered closed, `ValidatorFor<Page<Order>>` as `PageValidator<Order>`, with every closing its validator takes in turn; see [Dependency injection](inject.md#generic-models).

Without DI, construct the dependency graph manually and pass each nested validator to the parent constructor. The generated `AddressValidator` converts to the `ValidatorFor<Address>` parameter:

```csharp
var addressValidator = new AddressValidator();
var orderValidator   = new OrderValidator(addressValidator);
```

Deeper nesting follows the same pattern: each level receives its nested validators through its own constructor.
