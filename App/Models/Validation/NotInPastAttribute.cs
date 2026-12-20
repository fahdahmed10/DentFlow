using System.ComponentModel.DataAnnotations;
using App.Services;

namespace App.Models.Validation;

/// <summary>
/// Fails validation when a date and time is earlier than now in clinic time (e.g. booking an appointment
/// in the past). Unlike [NotInFuture] it compares the time as well, not only the date.
/// Runs on the server. The browser-side hint is the min="..." attribute on the input.
/// An empty value counts as valid here: [Required] is responsible for that case.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class NotInPastAttribute : ValidationAttribute
{
    public NotInPastAttribute()
        : base("{0} cannot be in the past.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var isInPast = value is DateTime dateTime && dateTime < ClinicTime.Now;

        return isInPast
            ? new ValidationResult(FormatErrorMessage(validationContext.DisplayName), new[] { validationContext.MemberName! })
            : ValidationResult.Success;
    }
}
