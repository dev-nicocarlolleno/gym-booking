using FluentValidation;

namespace GymBooking.Application.Abstractions.Validation;

internal static class RuleBuilderExtensions
{
    /// <summary>
    /// Required text whose length is checked after trimming, the same way the domain checks it,
    /// so surrounding spaces never turn a valid value into a validation error.
    /// </summary>
    public static IRuleBuilderOptions<T, string> RequiredText<T>(this IRuleBuilder<T, string> rule, int maxLength) =>
        rule
            .NotEmpty()
            .Must(value => value is null || value.Trim().Length <= maxLength)
            .WithMessage($"'{{PropertyName}}' must be {maxLength} characters or fewer.");
}