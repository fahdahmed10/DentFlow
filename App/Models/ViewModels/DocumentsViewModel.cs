using App.Models.Entities;

namespace App.Models.ViewModels;

public class DocumentsViewModel
{
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public List<DepartmentDocument> Documents { get; set; } = [];
    public List<ClinicalVisit> Visits { get; set; } = [];
}

public class DocumentEditViewModel
{
    public int DocumentId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string CurrentFileName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public int? VisitId { get; set; }
    public List<ClinicalVisit> Visits { get; set; } = [];
}
