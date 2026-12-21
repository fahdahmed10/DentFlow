using System.ComponentModel.DataAnnotations;
using App.Models.Validation;
using Microsoft.AspNetCore.Http;

namespace App.Models.ViewModels;

/// <summary>
/// The "My account" page. Only the fields below the "Editable" line are read from the form,
/// and each one only for the roles allowed to change it (see MyAccountController).
/// </summary>
public class MyAccountViewModel
{
    // ---------- Shown only (always filled from the database) ----------
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? CurrentPhotoPath { get; set; }

    public bool CanEditName { get; set; }
    public bool HasPatientRecord { get; set; }
    public bool HasDoctorRecord { get; set; }

    // ---------- Editable ----------
    [StringLength(150, ErrorMessage = "Full name cannot be longer than 150 characters.")]
    [RegularExpression(PatientRules.NamePattern, ErrorMessage = "Full name can contain only letters (spaces, apostrophes and hyphens between words are allowed).")]
    [Display(Name = "Full name")]
    public string? NewFullName { get; set; }

    [RegularExpression(PatientRules.PhonePattern, ErrorMessage = PatientRules.PhoneMessage)]
    [Display(Name = "Phone number")]
    public string? PhoneNumbers { get; set; }

    [StringLength(300, ErrorMessage = "Address cannot be longer than 300 characters.")]
    public string? Address { get; set; }

    [StringLength(1000, ErrorMessage = "Bio cannot be longer than 1000 characters.")]
    public string? Bio { get; set; }

    public IFormFile? Photo { get; set; }

    [Display(Name = "Remove current photo")]
    public bool RemovePhoto { get; set; }
}
