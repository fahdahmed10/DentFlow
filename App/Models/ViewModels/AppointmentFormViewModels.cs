using System.ComponentModel.DataAnnotations;
using App.Models.Validation;
using App.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace App.Models.ViewModels;

/// <summary>
/// Start and end of an appointment as typed in the form, in clinic local time.
/// The controller converts them to UTC with ClinicTime.ToUtc before saving.
/// Shared by the Book and Reschedule forms so both apply the same time rules.
/// </summary>
public abstract class AppointmentTimeViewModel : IValidatableObject
{
    public const int MaxDurationHours = 4;

    // Nullable so an empty field fails [Required] instead of silently becoming 0001-01-01.
    [Required(ErrorMessage = "Start time is required.")]
    [DataType(DataType.DateTime)]
    [NotInPast(ErrorMessage = "The appointment cannot start in the past.")]
    [Display(Name = "Start")]
    public DateTime? StartAt { get; set; }

    [Required(ErrorMessage = "End time is required.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "End")]
    public DateTime? EndAt { get; set; }

    // Rules that compare two fields run here, after the single-field attributes above have passed.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartAt is not { } start || EndAt is not { } end)
        {
            yield break; // [Required] already reported the missing value
        }

        if (end <= start)
        {
            yield return new ValidationResult("The end time must be after the start time.", new[] { nameof(EndAt) });
        }
        else if (end.Date != start.Date)
        {
            yield return new ValidationResult("The appointment must start and end on the same day.", new[] { nameof(EndAt) });
        }
        else if (end - start > TimeSpan.FromHours(MaxDurationHours))
        {
            yield return new ValidationResult($"An appointment cannot be longer than {MaxDurationHours} hours.", new[] { nameof(EndAt) });
        }

        if (!ClinicTime.Exists(start))
        {
            yield return new ValidationResult("This time does not exist because the clock moves forward (daylight saving).", new[] { nameof(StartAt) });
        }
        if (!ClinicTime.Exists(end))
        {
            yield return new ValidationResult("This time does not exist because the clock moves forward (daylight saving).", new[] { nameof(EndAt) });
        }
    }
}

/// <summary>
/// The "Book appointment" form. Staff choose the patient; a patient always books for themselves,
/// so the controller ignores PatientId for patients and uses their own record instead.
/// Length limits match Data/Configurations/AppointmentConfig.cs.
/// </summary>
public class AppointmentBookViewModel : AppointmentTimeViewModel
{
    [Display(Name = "Patient")]
    public int? PatientId { get; set; }

    [Required(ErrorMessage = "Please choose a doctor.")]
    [Display(Name = "Doctor")]
    public int? DoctorId { get; set; }

    [StringLength(500, ErrorMessage = "Reason cannot be longer than 500 characters.")]
    [Display(Name = "Reason for visit")]
    public string? Reason { get; set; }

    [StringLength(1000, ErrorMessage = "Notes cannot be longer than 1000 characters.")]
    [Display(Name = "Staff notes")]
    public string? Notes { get; set; }

    // Filled by the controller for display only; [BindNever] keeps them out of form binding.
    [BindNever] public bool ChoosePatient { get; set; }
    [BindNever] public IReadOnlyList<SelectListItem> PatientOptions { get; set; } = [];
    [BindNever] public IReadOnlyList<SelectListItem> DoctorOptions { get; set; } = [];
}

/// <summary>
/// The "Reschedule appointment" form: only the time changes. Patient and doctor stay the same.
/// </summary>
public class AppointmentRescheduleViewModel : AppointmentTimeViewModel
{
    [BindNever] public int AppointmentId { get; set; }
    [BindNever] public string PatientName { get; set; } = string.Empty;
    [BindNever] public string DoctorName { get; set; } = string.Empty;
    [BindNever] public DateTime CurrentStart { get; set; }
    [BindNever] public DateTime CurrentEnd { get; set; }
}
