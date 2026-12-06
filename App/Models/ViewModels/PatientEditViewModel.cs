using System.ComponentModel.DataAnnotations;
using App.Models.Validation;
using Microsoft.AspNetCore.Http;

namespace App.Models.ViewModels;

/// <summary>
/// The data the "Edit patient" form sends (member 5). Same fields and rules as PatientCreateViewModel,
/// plus the patient's ID, the photo choices and the table page to return to.
/// It is a separate class so editing never depends on changes made to the Create form.
/// Length limits match Data/Configurations/PatientConfig.cs.
/// </summary>
public class PatientEditViewModel
{
    // Identifies the row to update. The controller also checks it against the ID in the URL.
    public int PatientId { get; set; }

    // The table page the user came from, so Save/Cancel/Delete return to the same page.
    public int Page { get; set; } = 1;

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, ErrorMessage = "First name cannot be longer than 100 characters.")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = "First name can contain only letters (spaces, apostrophes and hyphens between words are allowed).")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Middle name cannot be longer than 100 characters.")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = "Middle name can contain only letters (spaces, apostrophes and hyphens between words are allowed).")]
    [Display(Name = "Middle name")]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, ErrorMessage = "Last name cannot be longer than 100 characters.")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = "Last name can contain only letters (spaces, apostrophes and hyphens between words are allowed).")]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required.")]
    [DataType(DataType.Date)]
    [NotInFuture]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Gender is required.")]
    [RegularExpression("^(Male|Female)$", ErrorMessage = "Please choose Male or Female.")]
    [Display(Name = "Gender")]
    public string Gender { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [RegularExpression(PatientRules.PhonePattern, ErrorMessage = PatientRules.PhoneMessage)]
    [StringLength(50, ErrorMessage = "Phone number cannot be longer than 50 characters.")]
    [Display(Name = "Phone number")]
    public string PhoneNumbers { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [RegularExpression(PatientRules.EmailPattern, ErrorMessage = PatientRules.EmailMessage)]
    [StringLength(100, ErrorMessage = "Email cannot be longer than 100 characters.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(200, ErrorMessage = "Address cannot be longer than 200 characters.")]
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;

    // ---------- Photo ----------
    // Shown only. The controller always re-reads the real path from the database,
    // so a tampered form cannot point a patient at (or delete) someone else's file.
    public string CurrentPhotoPath { get; set; } = string.Empty;

    public bool HasPhoto => !string.IsNullOrWhiteSpace(CurrentPhotoPath);

    // Optional replacement. No file chosen = keep the current photo.
    [Display(Name = "Replace photo")]
    public IFormFile? Photo { get; set; }

    // Tick to delete the current photo without uploading a new one.
    [Display(Name = "Remove current photo")]
    public bool RemovePhoto { get; set; }
}