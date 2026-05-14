using FluentAssertions;
using SharedKernel.Application;

namespace SharedKernel.Tests.Application;

public class ResultTests
{
    [Fact]
    public void Success_IsSuccess_True() =>
        Result.Success().IsSuccess.Should().BeTrue();

    [Fact]
    public void Failure_IsFailure_True_And_HasError()
    {
        var result = Result.Failure("oops");
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("oops");
    }

    [Fact]
    public void Success_T_CarriesValue()
    {
        var result = Result.Success(42);
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_T_HasNoValue_AndError()
    {
        var result = Result.Failure<int>("bad");
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be("bad");
    }
}
