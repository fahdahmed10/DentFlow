using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace App.Models.ViewModels;

public class DoctorListItem
{
    public int DoctorId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Bio { get; set; }

    public string? PhotoPath { get; set; }
}

public class DoctorDetailsViewModel
{
    public int DoctorId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Bio { get; set; }

    // Filled only for staff / admin (null = not allowed to see).
    public string? Email { get; set; }
    public string? LicenseNumber { get; set; }

    public bool CanEdit { get; set; }
    public bool IsOwnProfile { get; set; }

    public string? PhotoPath { get; set; }
}

public class DoctorEditViewModel
{
    public int DoctorId { get; set; }

    // Display only: the name belongs to the user account, not to the doctor profile.
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Specialty is required.")]
    [StringLength(120, ErrorMessage = "Specialty cannot be longer than 120 characters.")]
    public string Specialty { get; set; } = string.Empty;

    [Required(ErrorMessage = "License number is required.")]
    [StringLength(60, ErrorMessage = "License number cannot be longer than 60 characters.")]
    [Display(Name = "License number")]
    public string LicenseNumber { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Bio cannot be longer than 1000 characters.")]
    public string? Bio { get; set; }

    // Empty = the doctor uses the clinic's default calendar.
    [StringLength(255, ErrorMessage = "Calendar ID cannot be longer than 255 characters.")]
    [Display(Name = "Google Calendar ID")]
    public string? CalendarId { get; set; }

    // Shown only: the account the doctor must share the calendar with (null when sync is off).
    public string? CalendarServiceAccount { get; set; }

    // Shown only. The controller re-reads the real path from the database.
    public string CurrentPhotoPath { get; set; } = string.Empty;
    public bool HasPhoto => !string.IsNullOrWhiteSpace(CurrentPhotoPath);

    [Display(Name = "Photo")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Remove current photo")]
    public bool RemovePhoto { get; set; }
}