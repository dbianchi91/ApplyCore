using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using SharedKernel.Observability;
using FluentAssertions;

namespace SharedKernel.Tests.Observability;

public sealed class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithNoCorrelationIdHeader_GeneratesNewGuid()
    {
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        var ctx = new DefaultHttpContext();

        await middleware.InvokeAsync(ctx);

        ctx.Response.Headers.ContainsKey("X-Correlation-ID").Should().BeTrue();
        Guid.TryParse(ctx.Response.Headers["X-Correlation-ID"], out _).Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_WithExistingCorrelationIdHeader_PropagatesIt()
    {
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Correlation-ID"] = "my-trace-id";

        await middleware.InvokeAsync(ctx);

        ctx.Response.Headers["X-Correlation-ID"].ToString().Should().Be("my-trace-id");
    }

    [Fact]
    public async Task InvokeAsync_WithActiveActivity_TagsCorrelationId()
    {
        using var activitySource = new ActivitySource("test");
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = activitySource.StartActivity("test-span");
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers["X-Correlation-ID"] = "trace-abc";

        await middleware.InvokeAsync(ctx);

        activity!.GetTagItem("correlation.id").Should().Be("trace-abc");
    }
}
