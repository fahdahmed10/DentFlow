using System.ComponentModel.DataAnnotations;
using App.Models;
using App.Services;

namespace App.Models.ViewModels;

public class StaffRequestViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(150, ErrorMessage = "Full name cannot be longer than 150 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    [StringLength(256, ErrorMessage = "Email cannot be longer than 256 characters.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = PasswordPolicy.MinLength,
        ErrorMessage = "Password must be between {2} and {1} characters.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select Receptionist or Doctor.")]
    [Display(Name = "Requested role")]
    public string RequestedRole { get; set; } = string.Empty;

    [StringLength(120, ErrorMessage = "Specialty cannot be longer than 120 characters.")]
    public string? Specialty { get; set; }

    [StringLength(60, ErrorMessage = "License number cannot be longer than 60 characters.")]
    [Display(Name = "License number")]
    public string? LicenseNumber { get; set; }

    [StringLength(1000, ErrorMessage = "Bio cannot be longer than 1000 characters.")]
    public string? Bio { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RequestedRole != RoleNames.Receptionist && RequestedRole != RoleNames.Doctor)
        {
            yield return new ValidationResult(
                "Please select Receptionist or Doctor.",
                new[] { nameof(RequestedRole) });
            yield break;
        }

        if (RequestedRole != RoleNames.Doctor)
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(Specialty))
        {
            yield return new ValidationResult(
                "Specialty is required for a Doctor request.",
                new[] { nameof(Specialty) });
        }

        if (string.IsNullOrWhiteSpace(LicenseNumber))
        {
            yield return new ValidationResult(
                "License number is required for a Doctor request.",
                new[] { nameof(LicenseNumber) });
        }
    }
}
