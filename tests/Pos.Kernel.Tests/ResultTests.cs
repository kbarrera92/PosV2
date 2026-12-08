using Pos.Kernel.Results;

namespace Pos.Kernel.Tests;

public class ResultTests
{
    private static readonly Error SampleError = new("sample.error");

    [Fact]
    public void Success_Always_HasNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Failure_WithError_ExposesIt()
    {
        var result = Result.Failure(SampleError);

        Assert.False(result.IsSuccess);
        Assert.Same(SampleError, result.Error);
    }

    [Fact]
    public void Failure_NullError_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));
        Assert.Throws<ArgumentNullException>(() => Result.Failure<int>(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Error_BlankCode_Throws(string? code)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Error(code!));
    }

    [Fact]
    public void Value_OnSuccess_ReturnsIt()
    {
        Assert.Equal(5, Result.Success(5).Value);
    }

    [Fact]
    public void Value_OnFailure_Throws()
    {
        var result = Result.Failure<int>(SampleError);

        Assert.Throws<InvalidOperationException>(() => result.Value);
        Assert.Same(SampleError, result.Error);
    }
}
