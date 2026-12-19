using System.ComponentModel.DataAnnotations;
using App.Models.Validation;
using App.Services;

namespace App.Models.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(50, ErrorMessage = "{0} cannot be longer than {1} characters.")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = PatientRules.NameMessage)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "{0} cannot be longer than {1} characters.")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = PatientRules.NameMessage)]
    [Display(Name = "Middle name")]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(50, ErrorMessage = "{0} cannot be longer than {1} characters.")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = PatientRules.NameMessage)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required.")]
    [DataType(DataType.Date)]
    [NotInFuture]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Gender is required.")]
    [StringLength(20, ErrorMessage = "{0} cannot be longer than {1} characters.")]
    [RegularExpression("^(Male|Female)$", ErrorMessage = "Please choose Male or Female.")]
    public string Gender { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(PatientRules.PhonePattern, ErrorMessage = PatientRules.PhoneMessage)]
    [StringLength(100, ErrorMessage = "{0} cannot be longer than {1} characters.")]
    [Display(Name = "Phone number")]
    public string PhoneNumbers { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(300, ErrorMessage = "{0} cannot be longer than {1} characters.")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = PatientRules.EmailMessage)]
    [RegularExpression(PatientRules.EmailPattern, ErrorMessage = PatientRules.EmailMessage)]
    [StringLength(256, ErrorMessage = "{0} cannot be longer than {1} characters.")]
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
}
