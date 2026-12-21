using App.Models.Entities;

namespace App.Models.ViewModels;

public class DocumentsViewModel
{
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public List<DepartmentDocument> Documents { get; set; } = [];
    public List<ClinicalVisit> Visits { get; set; } = [];
}
