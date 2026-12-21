
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using App.Services;
namespace App.Models.ViewModels;

public class ClinicalVisitCreateViewModel
{
    [Required]
    [Display(Name = "Patient")]
    public int? PatientId { get; set; }

    [Required]
    [Display(Name = "Doctor")]
    public int? DoctorId { get; set; }

    [Required]
    [Display(Name = "Visit date")]
    [DataType(DataType.DateTime)]
    public DateTime? VisitDate { get; set; } = ClinicTime.Now;

    [Required]
    [RegularExpression("^(Consultation|Treatment|FollowUp)$",
        ErrorMessage = "Choose a valid visit stage.")]
    public string Stage { get; set; } = "Consultation";

    [StringLength(500)]
    public string? Outcome { get; set; }

    [StringLength(2000)]
    [Display(Name = "Clinical notes")]
    public string? ClinicalNotes { get; set; }

    // Optional link to an existing appointment.
    public int? AppointmentId { get; set; }

    // Used to populate dropdowns. These values are supplied by the controller,
    // not trusted from the submitted form.
    [BindNever]
    public IReadOnlyList<SelectListItem> PatientOptions { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SelectListItem> DoctorOptions { get; set; } = [];

    // A visit can contain multiple treatments.
    public List<TreatmentInputViewModel> Treatments { get; set; } = [];
}

public class TreatmentInputViewModel
{
    [Required]
    [StringLength(200)]
    [Display(Name = "Procedure")]
    public string Procedure { get; set; } = string.Empty;

    [Display(Name = "Tooth number")]
    [RegularExpression("^([1-4][1-8]|[5-8][1-5])$",
        ErrorMessage = "Enter a valid FDI tooth number (11-48 adult, 51-85 baby teeth).")]
    public int? ToothNumber { get; set; } //it stays optional here since a consultation may not involve a tooth

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Required]
    [Range(typeof(decimal), "0", "99999999.99",
        ErrorMessage = "Cost must be zero or greater.")]
    public decimal Cost { get; set; }
}
