using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;
using ZeroAlloc.Validation;
using ZeroAlloc.Validation.Generator;

namespace ZeroAlloc.Validation.Tests.Generator;

public class GeneratorRuleEmissionTests
{
    [Fact]
    public void Generator_EmitsNotEmpty_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Person { [NotEmpty] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("IsNullOrEmpty", generated, StringComparison.Ordinal);
        Assert.Contains("\"Name\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsMaxLength_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Person { [MaxLength(50)] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains(".Length > 50", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsGreaterThan_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Person { [GreaterThan(0)] public int Age { get; set; } }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("> 0", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_DefaultContinueMode_EmitsSeparateIf_NotElseIf()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Person
            {
                [NotEmpty]
                [MaxLength(50)]
                public string Name { get; set; } = "";
            }
            """;

        var generated = RunGeneratorGetSource(source);
        // In continue mode, rules are independent ifs — no else if
        Assert.DoesNotContain("else if", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_StopOnFirstFailure_EmitsElseIf()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Person
            {
                [StopOnFirstFailure]
                [NotEmpty]
                [MaxLength(50)]
                public string Name { get; set; } = "";
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("else if", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_StopOnFirstFailure_OnlyAffectsTaggedProperty()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Person
            {
                [StopOnFirstFailure]
                [NotEmpty]
                [MaxLength(50)]
                public string Name { get; set; } = "";

                [GreaterThan(0)]
                [LessThan(120)]
                public int Age { get; set; }
            }
            """;

        var generated = GeneratorTestHelper.WithoutValidateInto(RunGeneratorGetSource(source));
        // Name has else if (stop mode), but Age rules use separate if (continue mode)
        // The generated code has exactly one "else if" (for Name's second rule)
        var elseIfCount = CountOccurrences(generated, "else if");
        Assert.Equal(1, elseIfCount);
    }

    [Fact]
    public void Generator_SizesFailureBufferToRuleCount()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Person
            {
                [NotEmpty]
                [MaxLength(50)]
                public string Name { get; set; } = "";
                [GreaterThan(0)]
                public int Age { get; set; }
            }
            """;

        // 3 rules total: the scratch buffer is sized to the rule count, so a validation that
        // fails everything never has to grow it.
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("FailureBuffer(3)", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_UsesFailureBufferForModelWithNestedValidateType()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;

            [Validate]
            public class Address
            {
                [NotEmpty]
                public string Street { get; set; } = "";
            }

            [Validate]
            public class Customer
            {
                [NotEmpty]
                public string Name { get; set; } = "";
                public Address Address { get; set; } = new();
            }
            """;

        var customerSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("CustomerValidator", StringComparison.Ordinal));

        Assert.Contains("FailureBuffer", customerSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsNestedValidation_WithDotPrefix()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;

            [Validate]
            public class Address
            {
                [NotEmpty]
                public string Street { get; set; } = "";
            }

            [Validate]
            public class Customer
            {
                public Address Address { get; set; } = new();
            }
            """;

        var customerSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("CustomerValidator", StringComparison.Ordinal));

        Assert.Contains("global::ZeroAlloc.Validation.ValidatorFor<global::TestModels.Address> addressValidator", customerSource, StringComparison.Ordinal);
        Assert.Contains("_buf.PrefixFrom(_n, \"Address\");", customerSource, StringComparison.Ordinal);
        Assert.Contains("is not null", customerSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsFullyQualifiedValidatorName_ForCrossNamespaceNestedType()
    {
        var source = """
            namespace Models.Addresses
            {
                [ZeroAlloc.Validation.Validate]
                public class Address { [ZeroAlloc.Validation.NotEmpty] public string Street { get; set; } = ""; }
            }
            namespace Models.Orders
            {
                [ZeroAlloc.Validation.Validate]
                public class Order { public Models.Addresses.Address Shipping { get; set; } = new(); }
            }
            """;

        var orderSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("OrderValidator", StringComparison.Ordinal));

        Assert.Contains("global::ZeroAlloc.Validation.ValidatorFor<global::Models.Addresses.Address> shippingValidator", orderSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsNullGuard_ForNullableNestedProperty()
    {
        // The generated code must have the null guard
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;

            [Validate]
            public class Address { [NotEmpty] public string Street { get; set; } = ""; }

            [Validate]
            public class Customer { public Address? Address { get; set; } }
            """;

        var customerSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("CustomerValidator", StringComparison.Ordinal));

        Assert.Contains("is not null", customerSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_UsesFailureBufferForModelWithCollectionOfValidateType()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;

            [Validate]
            public class LineItem
            {
                [NotEmpty]
                public string Sku { get; set; } = "";
            }

            [Validate]
            public class Order
            {
                [NotEmpty]
                public string Reference { get; set; } = "";
                public List<LineItem> LineItems { get; set; } = new();
            }
            """;

        var orderSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("OrderValidator", StringComparison.Ordinal));

        Assert.Contains("FailureBuffer", orderSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsCollectionValidation_WithBracketIndex()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;

            [Validate]
            public class LineItem { [NotEmpty] public string Sku { get; set; } = ""; }

            [Validate]
            public class Order { public List<LineItem> Items { get; set; } = new(); }
            """;

        var orderSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("OrderValidator", StringComparison.Ordinal));

        Assert.Contains("global::ZeroAlloc.Validation.ValidatorFor<global::TestModels.LineItem> itemsValidator", orderSource, StringComparison.Ordinal);
        Assert.Contains("_buf.PrefixFrom(_c0N, \"Items\", _c0Idx);", orderSource, StringComparison.Ordinal);
        Assert.Contains("is not null", orderSource, StringComparison.Ordinal);
        Assert.Contains("foreach", orderSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_DetectsArrayOfValidateType()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;

            [Validate]
            public class Tag { [NotEmpty] public string Name { get; set; } = ""; }

            [Validate]
            public class Article { public Tag[] Tags { get; set; } = []; }
            """;

        var articleSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("ArticleValidator", StringComparison.Ordinal));

        Assert.Contains("global::ZeroAlloc.Validation.ValidatorFor<global::TestModels.Tag> tagsValidator", articleSource, StringComparison.Ordinal);
        Assert.Contains("FailureBuffer", articleSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsNullGuard_ForCollectionProperty()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;

            [Validate]
            public class Item { [NotEmpty] public string Name { get; set; } = ""; }

            [Validate]
            public class Bag { public List<Item>? Items { get; set; } }
            """;

        var bagSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("BagValidator", StringComparison.Ordinal));

        Assert.Contains("is not null", bagSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsNull_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [Null] public string? Name { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("is not null", generated, StringComparison.Ordinal);
        Assert.Contains("\"Name\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsEmpty_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [Empty] public string? Name { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("IsNullOrEmpty", generated, StringComparison.Ordinal);
        Assert.Contains("\"Name\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsEqual_Numeric_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [Equal(42.0)] public int Value { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("!= 42", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsEqual_String_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [Equal("active")] public string Status { get; set; } = ""; }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("!= \"active\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsNotEqual_Numeric_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [NotEqual(0.0)] public double Score { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("== 0", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsNotEqual_String_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [NotEqual("inactive")] public string Status { get; set; } = ""; }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("== \"inactive\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsGreaterThanOrEqualTo_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [GreaterThanOrEqualTo(0)] public int Age { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains(">= 0", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsLessThanOrEqualTo_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [LessThanOrEqualTo(100)] public int Score { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("<= 100", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsExclusiveBetween_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [ExclusiveBetween(0, 100)] public int Value { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("> 0", generated, StringComparison.Ordinal);
        Assert.Contains("< 100", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsLength_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [Length(2, 50)] public string Name { get; set; } = ""; }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains(".Length < 2", generated, StringComparison.Ordinal);
        Assert.Contains(".Length > 50", generated, StringComparison.Ordinal);
    }

    // Issue #316: a concrete enum uses the generic overload, which does not box the value the way
    // Enum.IsDefined(Type, object) did on every call.
    [Theory]
    [InlineData("Color", "!global::System.Enum.IsDefined<global::TestModels.Color>(instance.Hue)")]
    [InlineData("Color?", "instance.Hue.HasValue && !global::System.Enum.IsDefined<global::TestModels.Color>(instance.Hue.Value)")]
    public void Generator_EmitsIsInEnum_Check(string type, string condition)
    {
        var source = $$"""
            using ZeroAlloc.Validation;
            namespace TestModels;
            public enum Color { Red, Green, Blue }
            [Validate]
            public class Foo { [IsInEnum] public {{type}} Hue { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains(condition, generated, StringComparison.Ordinal);
        Assert.DoesNotContain("typeof(", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsPrecisionScale_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [PrecisionScale(5, 2)] public decimal Amount { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("ExceedsPrecisionScale", generated, StringComparison.Ordinal);
        Assert.Contains("5", generated, StringComparison.Ordinal);
        Assert.Contains("2", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsIsEnumName_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            public enum Color { Red, Green, Blue }
            [Validate]
            public class Foo { [IsEnumName(typeof(Color))] public string ColorName { get; set; } = ""; }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("IsDefined", generated, StringComparison.Ordinal);
        Assert.Contains("Color", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsMust_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Widget
            {
                [Must(nameof(IsValidCode))]
                public string Code { get; set; } = "";
                public bool IsValidCode(string value) => value.StartsWith("W", System.StringComparison.Ordinal);
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("!instance.IsValidCode(", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsMust_DefaultMessage()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Widget
            {
                [Must(nameof(IsValidCode))]
                public string Code { get; set; } = "";
                public bool IsValidCode(string value) => value.StartsWith("W", System.StringComparison.Ordinal);
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("Code is invalid.", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsWhen_Guard()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Order
            {
                public bool NeedsShipping { get; set; }
                [NotNull(When = nameof(IsShippingRequired))]
                public string? ShippingAddress { get; set; }
                public bool IsShippingRequired() => NeedsShipping;
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("instance.IsShippingRequired() &&", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsUnless_Guard()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Profile
            {
                public bool IsGuest { get; set; }
                [NotEmpty(Unless = nameof(AllowEmpty))]
                public string Name { get; set; } = "";
                public bool AllowEmpty() => IsGuest;
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("!instance.AllowEmpty() &&", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsBothWhenAndUnless_Guards()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Doc
            {
                public bool IsPublished { get; set; }
                public bool AllowShortTitle { get; set; }
                [MinLength(10, When = nameof(CheckTitle), Unless = nameof(ShortTitleOk))]
                public string Title { get; set; } = "";
                public bool CheckTitle() => IsPublished;
                public bool ShortTitleOk() => AllowShortTitle;
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("instance.CheckTitle() &&", generated, StringComparison.Ordinal);
        Assert.Contains("!instance.ShortTitleOk() &&", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_Placeholder_PropertyName_Replaced()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [NotEmpty(Message = "'{PropertyName}' is required")] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        // {PropertyName} replaced with "Name", so the emitted string literal is "'Name' is required"
        Assert.Contains("'Name' is required", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{PropertyName}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_Placeholder_ComparisonValue_Replaced()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [GreaterThan(18, Message = "Must be > {ComparisonValue}")] public int Age { get; set; } }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("Must be > 18", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{ComparisonValue}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_Placeholder_FromTo_Replaced()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [ExclusiveBetween(0, 100, Message = "Between {From} and {To}")] public double Value { get; set; } }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("Between 0 and 100", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{From}", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{To}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_Placeholder_MinMaxLength_Replaced()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [Length(2, 50, Message = "Length {MinLength}\u201350")] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("Length 2\u201350", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{MinLength}", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{MaxLength}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_Placeholder_MinLength_Replaced()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [MinLength(3, Message = "Min {MinLength} chars")] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("Min 3 chars", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{MinLength}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_Placeholder_MaxLength_Replaced()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [MaxLength(50, Message = "Max {MaxLength} chars")] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("Max 50 chars", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{MaxLength}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_Placeholder_InclusiveBetween_FromTo_Replaced()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [InclusiveBetween(1, 10, Message = "Between {From} and {To}")] public double Value { get; set; } }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("Between 1 and 10", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{From}", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("{To}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsMust_WithWhen_Guard()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Widget
            {
                public bool IsEnabled { get; set; }
                [Must(nameof(IsValidCode), When = nameof(EnabledCheck))]
                public string Code { get; set; } = "";
                public bool IsValidCode(string value) => value.StartsWith("W", System.StringComparison.Ordinal);
                public bool EnabledCheck() => IsEnabled;
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("instance.EnabledCheck() &&", generated, StringComparison.Ordinal);
        Assert.Contains("!instance.IsValidCode(", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ForwardsScoped_ToValidator()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace ZeroAlloc.Inject { public sealed class ScopedAttribute : System.Attribute {} }
            namespace TestModels;
            [Validate, global::ZeroAlloc.Inject.Scoped]
            public class Customer { [NotEmpty] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("[global::ZeroAlloc.Inject.ScopedAttribute]", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ForwardsTransient_ToValidator()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace ZeroAlloc.Inject { public sealed class TransientAttribute : System.Attribute {} }
            namespace TestModels;
            [Validate, global::ZeroAlloc.Inject.Transient]
            public class Order { [NotEmpty] public string Ref { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("[global::ZeroAlloc.Inject.TransientAttribute]", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ForwardsSingleton_ToValidator()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace ZeroAlloc.Inject { public sealed class SingletonAttribute : System.Attribute {} }
            namespace TestModels;
            [Validate, global::ZeroAlloc.Inject.Singleton]
            public class Country { [NotEmpty] public string Code { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("[global::ZeroAlloc.Inject.SingletonAttribute]", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_NoLifetime_EmitsNoLifetimeAttribute()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Plain { [NotEmpty] public string Value { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.DoesNotContain("ZeroAlloc.Inject", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsConstructorParam_ForNestedValidateType()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate] public class Address { [NotEmpty] public string Street { get; set; } = ""; }
            [Validate] public class Customer { public Address Home { get; set; } = new(); }
            """;

        var customerSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("CustomerValidator", StringComparison.Ordinal));

        Assert.Contains("global::ZeroAlloc.Validation.ValidatorFor<global::TestModels.Address> homeValidator", customerSource, StringComparison.Ordinal);
        Assert.Contains("_homeValidator", customerSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsConstructorParam_ForCollectionOfValidateType()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;
            [Validate] public class Item { [NotEmpty] public string Name { get; set; } = ""; }
            [Validate] public class Bag { public List<Item> Things { get; set; } = new(); }
            """;

        var bagSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("BagValidator", StringComparison.Ordinal));

        Assert.Contains("global::ZeroAlloc.Validation.ValidatorFor<global::TestModels.Item> thingsValidator", bagSource, StringComparison.Ordinal);
        Assert.Contains("_thingsValidator", bagSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_NoConstructor_WhenNoNestedProperties()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate] public class Plain { [NotEmpty] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);

        Assert.DoesNotContain("public PlainValidator(", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_TwoNestedProperties_SameType_TwoDistinctParams()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate] public class Address { [NotEmpty] public string Street { get; set; } = ""; }
            [Validate] public class Order
            {
                public Address Shipping { get; set; } = new();
                public Address Billing  { get; set; } = new();
            }
            """;

        var orderSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("OrderValidator", StringComparison.Ordinal));

        Assert.Contains("_shippingValidator", orderSource, StringComparison.Ordinal);
        Assert.Contains("_billingValidator", orderSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ValidateWith_SingleProperty_UsesSpecifiedValidatorType()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            public class Money { public decimal Amount { get; set; } }
            [Validate]
            public class MoneyValidator : ValidatorFor<Money>
            {
                public override global::ZeroAlloc.Validation.ValidationResult Validate(Money instance) =>
                    new(new global::ZeroAlloc.Validation.ValidationFailure[0]);
            }
            [Validate]
            public class Invoice
            {
                [ValidateWith(typeof(MoneyValidator))]
                public Money Total { get; set; } = new();
            }
            """;

        var invoiceSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("InvoiceValidator", StringComparison.Ordinal));

        // [ValidateWith] names one validator, so the constructor keeps that exact type.
        Assert.Contains("global::TestModels.MoneyValidator totalValidator", invoiceSource, StringComparison.Ordinal);
        Assert.Contains("_totalValidator", invoiceSource, StringComparison.Ordinal);
        Assert.Contains("_buf.PrefixFrom(_n, \"Total\");", invoiceSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ValidateWith_CollectionProperty_UsesSpecifiedValidatorType()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;
            public class Tag { public string Name { get; set; } = ""; }
            [Validate]
            public class TagValidator : ValidatorFor<Tag>
            {
                public override global::ZeroAlloc.Validation.ValidationResult Validate(Tag instance) =>
                    new(new global::ZeroAlloc.Validation.ValidationFailure[0]);
            }
            [Validate]
            public class Article
            {
                [ValidateWith(typeof(TagValidator))]
                public List<Tag> Tags { get; set; } = new();
            }
            """;

        var articleSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("ArticleValidator", StringComparison.Ordinal));

        Assert.Contains("global::TestModels.TagValidator tagsValidator", articleSource, StringComparison.Ordinal);
        Assert.Contains("_tagsValidator", articleSource, StringComparison.Ordinal);
        Assert.Contains("_buf.PrefixFrom(_c0N, \"Tags\", _c0Idx);", articleSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Analyzer_ZV0011_Fires_WhenValidateWithOnAlreadyValidatedType()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate] public class Address { [NotEmpty] public string Street { get; set; } = ""; }
            [Validate] public class Customer
            {
                [ValidateWith(typeof(AddressValidator))]
                public Address Home { get; set; } = new();
            }
            """;

        var diagnostics = RunGeneratorGetDiagnostics(source);
        Assert.Contains(diagnostics, d => string.Equals(d.Id, "ZV0011", StringComparison.Ordinal));
    }

    [Fact]
    public void Analyzer_ZV0012_Fires_WhenValidateWithTypeDoesNotMatchProperty()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate] public class Address { [NotEmpty] public string Street { get; set; } = ""; }
            [Validate] public class Name    { [NotEmpty] public string Value  { get; set; } = ""; }
            [Validate] public class Customer
            {
                [ValidateWith(typeof(NameValidator))]
                public Address Home { get; set; } = new();
            }
            """;

        var diagnostics = RunGeneratorGetDiagnostics(source);
        Assert.Contains(diagnostics, d => string.Equals(d.Id, "ZV0012", StringComparison.Ordinal));
    }

    [Fact]
    public void Generator_EmitsErrorCode_InFailureInitializer()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [NotEmpty(ErrorCode = "NAME_REQUIRED")] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("ErrorCode = \"NAME_REQUIRED\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsSeverity_Warning_InFailureInitializer()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [NotEmpty(Severity = Severity.Warning)] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("global::ZeroAlloc.Validation.Severity.Warning", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_OmitsErrorCode_WhenNull()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [NotEmpty] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.DoesNotContain("ErrorCode", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_OmitsSeverity_WhenError()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [NotEmpty] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.DoesNotContain("Severity", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EscapesSpecialChars_InErrorCode()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Item { [NotEmpty(ErrorCode = "CODE\"WITH\"QUOTES")] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("CODE\\\"WITH\\\"QUOTES", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_NestedPropagation_ForwardsErrorCodeAndSeverity()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Inner { [NotEmpty(ErrorCode = "E1", Severity = Severity.Warning)] public string Val { get; set; } = ""; }
            [Validate]
            public class Outer { public Inner Child { get; set; } = new(); }
            """;

        var outerSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("OuterValidator", StringComparison.Ordinal));

        // The child writes into the parent's buffer and PrefixFrom rewrites only the path, keeping
        // ErrorCode and Severity, issue #438; FailureBufferTests pins that.
        Assert.Contains("_childValidator.ValidateInto(instance.Child, ref _buf);", outerSource, StringComparison.Ordinal);
        Assert.Contains("_buf.PrefixFrom(_n, \"Child\");", outerSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_CollectionPropagation_ForwardsErrorCodeAndSeverity()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;
            [Validate]
            public class Item { [NotEmpty(ErrorCode = "E1")] public string Name { get; set; } = ""; }
            [Validate]
            public class Bag { public List<Item> Items { get; set; } = new(); }
            """;

        var bagSource = RunGeneratorGetSources(source)
            .First(s => s.Contains("BagValidator", StringComparison.Ordinal));

        // As for a nested member, issue #438; FailureBufferTests pins that ErrorCode and Severity are kept.
        Assert.Contains("_itemsValidator.ValidateInto(_c0Item, ref _buf);", bagSource, StringComparison.Ordinal);
        Assert.Contains("_buf.PrefixFrom(_c0N, \"Items\", _c0Idx);", bagSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsMatches_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [Matches(@"^\d{5}$")] public string Zip { get; set; } = ""; }
            """;
        var generated = RunGeneratorGetSource(source);
        // 1.5.3: [Matches] emits a `private static readonly Regex __Regex_<Prop>_<ruleIndex>` field
        // initialised with RegexOptions.Compiled. The call site lets null through rather than
        // matching it as "", see #280.
        Assert.Contains("__Regex_Zip_0", generated, StringComparison.Ordinal);
        Assert.Contains("instance.Zip is not null && (!__Regex_Zip_0.IsMatch(instance.Zip))", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("?? \"\"", generated, StringComparison.Ordinal);
        Assert.Contains("private static readonly global::System.Text.RegularExpressions.Regex __Regex_Zip_0", generated, StringComparison.Ordinal);
        Assert.Contains("global::System.Text.RegularExpressions.RegexOptions.Compiled", generated, StringComparison.Ordinal);
        // EscapeString in the generator converts \ to \\, so the emitted literal contains ^\\d{5}$
        Assert.Contains(@"^\\d{5}$", generated, StringComparison.Ordinal);
        // Old shape must be gone — static Regex.IsMatch(input, pattern) is the pre-1.5.3 emission.
        Assert.DoesNotContain("Regex.IsMatch(instance", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsMatches_TwoOnOneProperty_DeclaresOneFieldPerRule()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo
            {
                [Matches("^a")]
                [Matches("z$")]
                public string Code { get; set; } = "";
            }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("private static readonly global::System.Text.RegularExpressions.Regex __Regex_Code_0", generated, StringComparison.Ordinal);
        Assert.Contains("private static readonly global::System.Text.RegularExpressions.Regex __Regex_Code_1", generated, StringComparison.Ordinal);
        Assert.Contains("(!__Regex_Code_0.IsMatch(instance.Code))", generated, StringComparison.Ordinal);
        Assert.Contains("(!__Regex_Code_1.IsMatch(instance.Code))", generated, StringComparison.Ordinal);
        Assert.Contains("\"^a\"", generated, StringComparison.Ordinal);
        Assert.Contains("\"z$\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsEmailAddress_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [EmailAddress] public string Email { get; set; } = ""; }
            """;
        var generated = RunGeneratorGetSource(source);
        // A null passes, as it passes the length and comparison rules, see #280.
        Assert.Contains(
            "instance.Email is not null && (!global::ZeroAlloc.Validation.Internal.EmailValidator.IsValid(instance.Email))",
            generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_EmitsInclusiveBetween_Check()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [InclusiveBetween(1, 10)] public int Value { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains(">= 1", generated, StringComparison.Ordinal);
        Assert.Contains("<= 10", generated, StringComparison.Ordinal);
    }

    private static int CountOccurrences(string text, string value)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }

    private static System.Collections.Generic.IReadOnlyList<Diagnostic> RunGeneratorGetDiagnostics(string source)
    {
        var systemRuntime = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [CSharpSyntaxTree.ParseText(source)],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(ValidateAttribute).Assembly.Location),
                MetadataReference.CreateFromFile(System.IO.Path.Combine(systemRuntime, "System.Runtime.dll")),
                MetadataReference.CreateFromFile(typeof(System.Collections.Generic.List<>).Assembly.Location),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new ValidatorGenerator();
        var driver = CSharpGeneratorDriver.Create(generator).RunGenerators(compilation);
        return driver.GetRunResult().Diagnostics;
    }

    private static string RunGeneratorGetSource(string source)
    {
        // Include System.Runtime so Roslyn can fully resolve attribute constructor argument types.
        var systemRuntime = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [CSharpSyntaxTree.ParseText(source)],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(ValidateAttribute).Assembly.Location),
                MetadataReference.CreateFromFile(System.IO.Path.Combine(systemRuntime, "System.Runtime.dll")),
                MetadataReference.CreateFromFile(typeof(System.Collections.Generic.List<>).Assembly.Location),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new ValidatorGenerator();
        var driver = CSharpGeneratorDriver.Create(generator).RunGenerators(compilation);
        var result = driver.GetRunResult();
        return result.GeneratedTrees[0].ToString();
    }

    private static IReadOnlyList<string> RunGeneratorGetSources(string source)
    {
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            [CSharpSyntaxTree.ParseText(source)],
            [
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(ValidateAttribute).Assembly.Location),
                MetadataReference.CreateFromFile(
                    System.IO.Path.Combine(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "System.Runtime.dll")),
                MetadataReference.CreateFromFile(typeof(System.Collections.Generic.List<>).Assembly.Location),
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new ValidatorGenerator();
        var driver = CSharpGeneratorDriver.Create(generator).RunGenerators(compilation);
        return driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()).ToList();
    }

    [Fact]
    public void Generator_PropertyValue_NonNullableValueType_EmitsInterpolatedAccess()
    {
        // int property → Convert.ToString with InvariantCulture for locale-safe formatting
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [GreaterThan(0, Message = "Must be > 0, got {PropertyValue}.")] public int Age { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("{System.Convert.ToString(instance.Age, System.Globalization.CultureInfo.InvariantCulture)}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_PropertyValue_String_EmitsNullCoalesce()
    {
        // string property → {instance.Name ?? "null"}
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [MaxLength(5, Message = "Got {PropertyValue}.")] public string Name { get; set; } = ""; }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("instance.Name ?? \"null\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_PropertyValue_NullableValueType_EmitsNullableToString()
    {
        // int? property → null-guarded Convert.ToString with InvariantCulture
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [GreaterThan(0, Message = "Got {PropertyValue}.")] public int? Score { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("instance.Score is null ? \"null\" : System.Convert.ToString(instance.Score.Value, System.Globalization.CultureInfo.InvariantCulture)", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_PropertyValue_MixedWithCompileTimePlaceholders()
    {
        // Both {PropertyName} (compile-time) and {PropertyValue} (runtime) in same message
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [GreaterThan(0, Message = "{PropertyName} must be > 0, got {PropertyValue}.")] public int Age { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        // {PropertyName} is substituted at code-gen time → "Age" appears as literal
        Assert.Contains("Age must be > 0, got ", generated, StringComparison.Ordinal);
        // {PropertyValue} becomes interpolation hole with invariant-culture formatting
        Assert.Contains("{System.Convert.ToString(instance.Age, System.Globalization.CultureInfo.InvariantCulture)}", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_PropertyValue_NotInMessage_EmitsPlainStringLiteral()
    {
        // Regression guard: no {PropertyValue} → no interpolated string emitted
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Foo { [GreaterThan(0, Message = "Must be positive.")] public int Age { get; set; } }
            """;
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("\"Must be positive.\"", generated, StringComparison.Ordinal);
        // Should NOT be an interpolated string
        Assert.DoesNotContain("$\"Must be positive.\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_DisplayName_UsesDisplayNameInDefaultMessage()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [DisplayName("First Name")]
                [NotEmpty]
                public string Forename { get; set; } = "";
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("\"First Name must not be empty.\"", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Forename must not be empty.\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_DisplayName_SubstitutesPropertyNamePlaceholder()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [DisplayName("ZIP Code")]
                [Matches(@"^\d{5}$", Message = "{PropertyName} must be 5 digits.")]
                public string ZipCode { get; set; } = "";
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("\"ZIP Code must be 5 digits.\"", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("\"ZipCode must be 5 digits.\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_NoDisplayName_UsesRawPropertyName()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [NotEmpty]
                public string Forename { get; set; } = "";
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("\"Forename must not be empty.\"", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ValidatorStop_FlatPath_EmitsCountCheckAfterEachPropertyGroup()
    {
        // Both groups can produce several failures (two rules, no per-property stop), so each
        // keeps its own buffer snapshot and count check.
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate(StopOnFirstFailure = true)]
            public class M
            {
                [NotEmpty]
                [MinLength(3)]
                public string Name { get; set; } = "";

                [GreaterThan(0)]
                [LessThan(150)]
                public int Age { get; set; }
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("_b0 = _buf.Count", generated, StringComparison.Ordinal);
        Assert.Contains("_buf.Count > _b0", generated, StringComparison.Ordinal);
        Assert.Contains("_b1 = _buf.Count", generated, StringComparison.Ordinal);
        Assert.Contains("_buf.Count > _b1", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ValidatorStop_FlatPath_SingleFailureGroups_ReturnDirectly()
    {
        // Each group carries one rule, so under model-level fail-fast each returns its result
        // array directly — no snapshot, no count check, no buffer.
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate(StopOnFirstFailure = true)]
            public class M
            {
                [NotEmpty]
                public string Name { get; set; } = "";

                [GreaterThan(0)]
                public int Age { get; set; }
            }
            """;

        var generated = GeneratorTestHelper.WithoutValidateInto(RunGeneratorGetSource(source));
        Assert.DoesNotContain("_b0 = _buf.Count", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("_buf", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Array.Copy", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ValidatorStop_NestedPath_EmitsFailuresCountCheckAfterEachPropertyGroup()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Inner { [NotEmpty] public string X { get; set; } = ""; }

            [Validate(StopOnFirstFailure = true)]
            public class Outer
            {
                [NotEmpty]
                public string Reference { get; set; } = "";

                public Inner? Item { get; set; }
            }
            """;

        var generated = RunGeneratorGetSources(source)
            .First(s => s.Contains("class OuterValidator", StringComparison.Ordinal));
        Assert.Contains("_b0 = _buf.Count", generated, StringComparison.Ordinal);
        Assert.Contains("_buf.Count > _b0", generated, StringComparison.Ordinal);
        Assert.Contains("_b1 = _buf.Count", generated, StringComparison.Ordinal);
        Assert.Contains("_buf.Count > _b1", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_ValidatorStop_Default_NoCountChecks()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [NotEmpty]
                public string Name { get; set; } = "";

                [GreaterThan(0)]
                public int Age { get; set; }
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.DoesNotContain("_b0 =", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("_b1 =", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_MixedPath_UsesFailureBuffer_NotList()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class Inner { [NotEmpty] public string X { get; set; } = ""; }
            [Validate]
            public class Outer { public Inner? Item { get; set; } }
            """;

        var generated = RunGeneratorGetSources(source)
            .First(s => s.Contains("class OuterValidator", StringComparison.Ordinal));
        Assert.Contains("FailureBuffer", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("List<global::ZeroAlloc.Validation.ValidationFailure>", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_FlatPath_UsesPooledFailureBuffer()
    {
        // The flat path used to stage failures in a `new ValidationFailure[N]` and copy out of it,
        // which cost an allocation the nested path had never paid. Both now share the pooled buffer.
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [NotEmpty]
                [MinLength(3)]
                public string Name { get; set; } = "";
            }
            """;

        var generated = RunGeneratorGetSource(source);

        Assert.Contains("FailureBuffer", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("new global::ZeroAlloc.Validation.ValidationFailure[2]", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Array.Copy", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_SkipWhen_EmitsGuardAtTopOfValidate()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            [SkipWhen(nameof(ShouldSkip))]
            public class M
            {
                [NotEmpty]
                public string Name { get; set; } = "";
                public bool ShouldSkip() => true;
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("instance.ShouldSkip()", generated, StringComparison.Ordinal);
        Assert.Contains("Array.Empty", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_NoSkipWhen_NoGuardEmitted()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M { [NotEmpty] public string Name { get; set; } = ""; }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.DoesNotContain("ShouldSkip", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_CustomValidation_EmitsForeachCallAfterOtherValidation()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;
            [Validate]
            public class M
            {
                [NotEmpty]
                public string Name { get; set; } = "";

                [CustomValidation]
                public IEnumerable<ValidationFailure> Validate() =>
                    System.Array.Empty<ValidationFailure>();
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("instance.Validate()", generated, StringComparison.Ordinal);
        Assert.Contains("_buf.Add", generated, StringComparison.Ordinal);
        // Custom validation is called after property rules
        var nameCheckIdx = generated.IndexOf("IsNullOrEmpty", StringComparison.Ordinal);
        var customCallIdx = generated.IndexOf("instance.Validate()", StringComparison.Ordinal);
        Assert.True(customCallIdx > nameCheckIdx, "Custom validation should appear after property rules");
    }

    [Fact]
    public void Generator_MultipleCustomValidation_EmitsBothInDeclarationOrder()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;
            [Validate]
            public class M
            {
                [CustomValidation]
                public IEnumerable<ValidationFailure> ValidateFirst() =>
                    System.Array.Empty<ValidationFailure>();

                [CustomValidation]
                public IEnumerable<ValidationFailure> ValidateSecond() =>
                    System.Array.Empty<ValidationFailure>();
            }
            """;

        var generated = RunGeneratorGetSource(source);
        var firstIdx = generated.IndexOf("instance.ValidateFirst()", StringComparison.Ordinal);
        var secondIdx = generated.IndexOf("instance.ValidateSecond()", StringComparison.Ordinal);
        Assert.True(firstIdx >= 0 && secondIdx >= 0, "Both methods should be called");
        Assert.True(firstIdx < secondIdx, "ValidateFirst should appear before ValidateSecond");
    }

    [Fact]
    public void Generator_StopOnFirstFailure_WithCustomValidation_EmitsCustomCallsAfterPropertyGroups()
    {
        var source = """
            using ZeroAlloc.Validation;
            using System.Collections.Generic;
            namespace TestModels;
            [Validate(StopOnFirstFailure = true)]
            public class M
            {
                [NotEmpty]
                public string Name { get; set; } = "";

                [CustomValidation]
                internal IEnumerable<ValidationFailure> Validate() =>
                    System.Array.Empty<ValidationFailure>();
            }
            """;

        var generated = RunGeneratorGetSource(source);
        // Custom validation call must appear after the stop-on-first-failure guard for Name
        var stopGuardIdx = generated.IndexOf("_buf.Count", StringComparison.Ordinal);
        var customCallIdx = generated.IndexOf("instance.Validate()", StringComparison.Ordinal);
        Assert.True(stopGuardIdx >= 0, "Expected stop-on-first-failure guard (_buf.Count)");
        Assert.True(customCallIdx > stopGuardIdx, "Custom validation call must appear after property group guard");
    }

    [Fact]
    public void Analyzer_ZV0013_Fires_WhenCustomValidationMethodHasWrongSignature()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [CustomValidation]
                public void Validate() { }
            }
            """;

        var diagnostics = RunGeneratorGetDiagnostics(source);
        Assert.Contains(diagnostics, d => string.Equals(d.Id, "ZV0013", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("System.Collections.Generic.IEnumerable<ValidationFailure>")]
    [InlineData("ValidationFailure[]")]
    [InlineData("System.ReadOnlySpan<ValidationFailure>")]
    public void Analyzer_ZV0013_Accepts_SupportedReturnTypes(string returnType)
    {
        var source = $$"""
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [CustomValidation]
                public {{returnType}} Check() => default!;
            }
            """;

        var diagnostics = RunGeneratorGetDiagnostics(source);
        Assert.DoesNotContain(diagnostics, d => string.Equals(d.Id, "ZV0013", StringComparison.Ordinal));
    }

    [Fact]
    public void Analyzer_ZV0013_Fires_WhenCustomValidationReturnsWrongElementType()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [CustomValidation]
                public string[] Check() => default!;
            }
            """;

        var diagnostics = RunGeneratorGetDiagnostics(source);
        Assert.Contains(diagnostics, d => string.Equals(d.Id, "ZV0013", StringComparison.Ordinal));
    }

    [Fact]
    public void Generator_CustomValidationArray_IteratesWithoutEnumerator()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [NotEmpty]
                public string Name { get; set; } = "";

                [CustomValidation]
                public ValidationFailure[] Check() => System.Array.Empty<ValidationFailure>();
            }
            """;

        // An array's foreach compiles to indexing, so no enumerator is created and a method
        // returning Array.Empty costs nothing on the valid path.
        var generated = RunGeneratorGetSource(source);
        Assert.Contains("foreach (var _cf in instance.Check())", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_CustomValidationSpan_IteratesByReference()
    {
        var source = """
            using ZeroAlloc.Validation;
            namespace TestModels;
            [Validate]
            public class M
            {
                [NotEmpty]
                public string Name { get; set; } = "";

                [CustomValidation]
                public System.ReadOnlySpan<ValidationFailure> Check() => default;
            }
            """;

        var generated = RunGeneratorGetSource(source);
        Assert.Contains("foreach (ref readonly var _cf in _cv0)", generated, StringComparison.Ordinal);
    }
}
