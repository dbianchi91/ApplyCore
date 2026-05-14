using System.Diagnostics.Metrics;
using FluentAssertions;
using FluentValidation;
using IdentityService.Application.Behaviors;
using MediatR;
using SharedKernel.Application;
using SharedKernel.Observability;

namespace IdentityService.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    private sealed class TestCommand : ICommand<Result> { public string Email { get; init; } = ""; }

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator() => RuleFor(x => x.Email).NotEmpty().WithErrorCode("NotEmpty");
    }

    [Fact]
    public async Task Handle_WithInvalidRequest_RecordsValidationErrorMetric()
    {
        var recorded = new List<(long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == BusinessMetrics.MeterName &&
                instrument.Name == "applycore.validation.errors")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            recorded.Add((value, tags.ToArray())));
        listener.Start();

        using var metrics = new BusinessMetrics();
        var behavior = new ValidationBehavior<TestCommand, Result>(
            [new TestCommandValidator()], metrics);
        var command = new TestCommand { Email = "" };

        var result = await behavior.Handle(command, () => Task.FromResult(Result.Success()), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        recorded.Should().ContainSingle();
        recorded[0].Tags.Should().Contain(t => t.Key == "property.name" && (string)t.Value! == "Email");
        recorded[0].Tags.Should().Contain(t => t.Key == "error.code" && (string)t.Value! == "NotEmpty");
    }

    [Fact]
    public async Task Handle_WithValidRequest_DoesNotRecordMetricAndCallsNext()
    {
        var recorded = new List<long>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "applycore.validation.errors")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, _, _) => recorded.Add(value));
        listener.Start();

        using var metrics = new BusinessMetrics();
        var behavior = new ValidationBehavior<TestCommand, Result>(
            [new TestCommandValidator()], metrics);
        var command = new TestCommand { Email = "valid@test.com" };
        var nextCalled = false;

        await behavior.Handle(command, () => { nextCalled = true; return Task.FromResult(Result.Success()); }, CancellationToken.None);

        recorded.Should().BeEmpty();
        nextCalled.Should().BeTrue();
    }
}
