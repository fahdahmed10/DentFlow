namespace App.Models.ViewModels;

public record StatRow(string Label, int Count, decimal? Total = null);

public class DashboardViewModel
{
    public int Patients { get; set; }
    public int Doctors { get; set; }
    public int NewInquiries { get; set; }
    public List<StatRow> AppointmentsByStatus { get; set; } = [];
    public List<StatRow> VisitsByMonth { get; set; } = [];
    public List<StatRow> PatientsPerDoctor { get; set; } = [];
    public List<StatRow> Treatments { get; set; } = [];
}
