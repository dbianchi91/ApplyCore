using FluentValidation;
using MediatR;
using SharedKernel.Application;
using SharedKernel.Observability;

namespace StartupRegistryService.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    BusinessMetrics metrics)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0)
        {
            foreach (var failure in failures)
                metrics.RecordValidationError(failure.PropertyName, failure.ErrorCode);

            var errors = string.Join("; ", failures.Select(f => f.ErrorMessage));

            if (typeof(TResponse) == typeof(Result))
                return (TResponse)(object)Result.Failure(errors);

            var genericMethod = typeof(Result).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .First(m => m.Name == nameof(Result.Failure) && m.IsGenericMethod)
                .MakeGenericMethod(typeof(TResponse).GetGenericArguments()[0]);
            return (TResponse)genericMethod.Invoke(null, [errors])!;
        }

        return await next();
    }
}
