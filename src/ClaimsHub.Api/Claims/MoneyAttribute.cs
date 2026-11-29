using System.ComponentModel.DataAnnotations;

namespace ClaimsHub.Api.Claims;

// The amount must fit a numeric(18,2) column exactly, so Postgres never rounds or overflows.
// Sign and limit rules stay in the Claim entity.
[AttributeUsage(AttributeTargets.Property)]
public class MoneyAttribute : ValidationAttribute
{
    private const int DecimalPlaces = 2;
    private const decimal MaxAbsoluteValue = 9_999_999_999_999_999.99m;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not decimal amount)
            return ValidationResult.Success;
        if (decimal.Round(amount, DecimalPlaces) != amount)
            return new ValidationResult($"{validationContext.DisplayName} must have at most {DecimalPlaces} decimal places.");
        if (Math.Abs(amount) > MaxAbsoluteValue)
            return new ValidationResult($"{validationContext.DisplayName} is too large.");
        return ValidationResult.Success;
    }
}
