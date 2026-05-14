using SharedKernel.Application;
using SharedKernel.Domain;

namespace IdentityService.Domain.ValueObjects;

public sealed record Email : ValueObject
{
    public string Value { get; }
    private Email(string value) => Value = value;

    public static Result<Email> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<Email>("Email cannot be empty.");
        if (!value.Contains('@') || !value.Contains('.'))
            return Result.Failure<Email>("Email format is invalid.");
        return Result.Success(new Email(value.ToLowerInvariant().Trim()));
    }

    public override string ToString() => Value;
}
