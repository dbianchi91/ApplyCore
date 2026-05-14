using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace SharedKernel.Observability;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    private const string Header = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[Header].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        context.Response.Headers[Header] = correlationId;

        var activity = Activity.Current;
        if (activity is not null)
        {
            activity.SetTag("correlation.id", correlationId);
            activity.SetBaggage("correlation.id", correlationId);
        }

        using (LogContext.PushProperty("CorrelationId", correlationId))
            await next(context);
    }
}
