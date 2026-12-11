using System.Runtime.CompilerServices;

namespace FnUtil.Tests;


public class ResultSuccessTypeTests
{
    [Fact]
    public void Value_StoresProvidedValue()
    {
        var s = new ResultSuccessType<int>(42);
        Assert.Equal(42, s.Value);
    }


    [Fact]
    public void Equality_SameValue_AreEqual()
    {
        var a = new ResultSuccessType<int>(42);
        var b = new ResultSuccessType<int>(42);
        Assert.Equal(a, b);
    }


    [Fact]
    public void Equality_DifferentValues_AreNotEqual()
    {
        var a = new ResultSuccessType<int>(1);
        var b = new ResultSuccessType<int>(2);
        Assert.NotEqual(a, b);
    }
}


public class ResultErrorTypeTests
{
    [Fact]
    public void Error_StoresProvidedError()
    {
        var e = new ResultErrorType<string>("oops");
        Assert.Equal("oops", e.Error);
    }


    [Fact]
    public void Equality_SameError_AreEqual()
    {
        var a = new ResultErrorType<string>("oops");
        var b = new ResultErrorType<string>("oops");
        Assert.Equal(a, b);
    }


    [Fact]
    public void Equality_DifferentErrors_AreNotEqual()
    {
        var a = new ResultErrorType<string>("one");
        var b = new ResultErrorType<string>("two");
        Assert.NotEqual(a, b);
    }
}


public class SuccessResultTests
{

    [Fact]
    public void CanBeEasilyCreated()
    {
        _ = Success(5);
    }
}


public class ErrorResultTests
{

    [Fact]
    public void CanBeEasilyCreated()
    {
        _ = Error("Error message.");
    }
}


public class ResultTests
{

    // Keeps the set of cases closed: only types in FnUtil can derive from Result, and
    // the compiler checks that a switch over a Result handles every case.
    [Fact]
    public void Result_IsAClosedType()
    {
        Assert.True(typeof(Result<int, string>).IsDefined(typeof(IsClosedTypeAttribute), inherit: false));
    }


    [Fact]
    public void Equals_WhenSuccessAndErrorCarryTheSameValue_IsFalse()
    {
        Result<string, string> success = Success("a");
        Result<string, string> error = Error("a");

        Assert.NotEqual(success, error);
        Assert.True(success.IsSuccess);
        Assert.True(error.IsError);
    }


    [Fact]
    public void IsSuccessful_WhenWrappingASuccessResult_ReturnsTrue()
    {
        Assert.True(SuccessE<int, string>(5).IsSuccess);
    }


    [Fact]
    public void IsSuccessful_WhenWrappingAnErrorResult_ReturnsFalse()
    {
        Assert.False(ErrorE<int, string>("Error message").IsSuccess);
    }


    [Fact]
    public void IsError_WhenWrappingASuccessResult_ReturnsFalse()
    {
        Assert.False(SuccessE<int, string>(5).IsError);
    }


    [Fact]
    public void IsError_WhenWrappingAnErrorResult_ReturnsTrue()
    {
        Assert.True(ErrorE<int, string>("Error message").IsError);
    }
}
