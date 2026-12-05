using System.ComponentModel.DataAnnotations;

namespace App.Models.Validation;

/// <summary>
/// Fails validation when a date is later than today (e.g. a date of birth in the future).
/// Runs on the server. The browser-side check is the max="..." attribute on the date input.
/// An empty value counts as valid here: [Required] is responsible for that case.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class NotInFutureAttribute : ValidationAttribute
{
    public NotInFutureAttribute()
        : base("{0} cannot be in the future.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var isInFuture = value switch
        {
            DateOnly date => date > today,
            DateTime dateTime => DateOnly.FromDateTime(dateTime) > today,
            _ => false
        };

        return isInFuture
            ? new ValidationResult(FormatErrorMessage(validationContext.DisplayName), new[] { validationContext.MemberName! })
            : ValidationResult.Success;
    }
}
