using SharedKernel.Application;
using SharedKernel.Domain;

namespace StartupRegistryService.Domain.ValueObjects;

public sealed record VatNumber : ValueObject
{
    public string Value { get; }
    private VatNumber(string value) => Value = value;

    public static Result<VatNumber> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<VatNumber>("VAT number cannot be empty.");
        var trimmed = value.Trim().ToUpperInvariant();
        if (trimmed.Length < 5 || trimmed.Length > 15)
            return Result.Failure<VatNumber>("VAT number must be between 5 and 15 characters.");
        return Result.Success(new VatNumber(trimmed));
    }

    public override string ToString() => Value;
}
