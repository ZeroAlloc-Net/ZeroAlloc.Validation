using System.Linq;
using Xunit;
using ZeroAlloc.Validation.Internal;

namespace ZeroAlloc.Validation.Tests;

public class FailureBufferTests
{
    private static ValidationFailure Failure(string name) => new()
    {
        PropertyName = name,
        ErrorMessage = name + " failed",
        ErrorCode = name + "Code",
        Severity = Severity.Warning,
    };

    [Fact]
    public void PrefixFrom_RewritesOnlyEntriesFromStart()
    {
        var buf = new FailureBuffer(4);
        buf.Add(Failure("A"));
        var start = buf.Count;
        buf.Add(Failure("B"));
        buf.Add(Failure("C"));

        buf.PrefixFrom(start, "Child");

        var failures = buf.ToResult().Failures.ToArray();
        Assert.Equal(new[] { "A", "Child.B", "Child.C" }, failures.Select(f => f.PropertyName), System.StringComparer.Ordinal);
        Assert.Equal("B failed", failures[1].ErrorMessage);
        Assert.Equal("BCode", failures[1].ErrorCode);
        Assert.Equal(Severity.Warning, failures[1].Severity);
    }

    [Fact]
    public void PrefixFrom_WithIndex_FormatsBrackets()
    {
        var buf = new FailureBuffer(4);
        buf.Add(Failure("B"));

        buf.PrefixFrom(0, "Lines", 2);

        Assert.Equal("Lines[2].B", buf.ToResult().Failures[0].PropertyName);
    }

    [Fact]
    public void PrefixFrom_StartEqualsCount_NoOp()
    {
        var buf = new FailureBuffer(4);
        buf.Add(Failure("A"));

        buf.PrefixFrom(buf.Count, "Child");

        Assert.Equal("A", buf.ToResult().Failures[0].PropertyName);
    }
}
