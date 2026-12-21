using System.ComponentModel.DataAnnotations;
using App.Models.Validation;

namespace App.Models.ViewModels;

public class ContactFormViewModel
{
    [Required, StringLength(50), Display(Name = "First name")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = PatientRules.NameMessage)]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(50), Display(Name = "Middle name (optional)")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = PatientRules.NameMessage)]
    public string? MiddleName { get; set; }

    [Required, StringLength(50), Display(Name = "Last name")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = PatientRules.NameMessage)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(256)]
    [RegularExpression(PatientRules.EmailPattern, ErrorMessage = PatientRules.EmailMessage)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(40)]
    [RegularExpression(PatientRules.PhonePattern, ErrorMessage = PatientRules.PhoneMessage)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 10)]
    public string Message { get; set; } = string.Empty;
}
