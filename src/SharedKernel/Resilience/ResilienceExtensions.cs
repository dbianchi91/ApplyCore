using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Retry;

namespace SharedKernel.Resilience;

public static class ResilienceExtensions
{
    /// <summary>
    /// Registers a named HttpClient with standard retry (3x exponential) and circuit breaker (5 failures / 30s → open 15s).
    /// </summary>
    public static IHttpStandardResiliencePipelineBuilder AddApplyCoreHttpClient<TClient>(
        this IServiceCollection services) where TClient : class =>
        services.AddHttpClient<TClient>()
            .AddStandardResilienceHandler(opt =>
            {
                opt.Retry.MaxRetryAttempts = 3;
                opt.Retry.Delay = TimeSpan.FromSeconds(1);
                opt.Retry.BackoffType = DelayBackoffType.Exponential;
                opt.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
                opt.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);
            });

    /// <summary>
    /// Registers a "database" resilience pipeline: 3 retries, exponential backoff, on SocketException / TimeoutException.
    /// Inject ResiliencePipelineProvider&lt;string&gt; and call .GetPipeline("database").
    /// </summary>
    public static IServiceCollection AddApplyCoreResiliencePipelines(
        this IServiceCollection services) =>
        services.AddResiliencePipeline("database", builder =>
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromSeconds(1),
                ShouldHandle = new PredicateBuilder()
                    .Handle<System.Net.Sockets.SocketException>()
                    .Handle<TimeoutException>()
            }));
}
