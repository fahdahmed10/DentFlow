namespace App.Models.ViewModels;

public record StatRow(string Label, int Count, decimal? Total = null);

// One big number at the top of the dashboard. Tone is a Bootstrap colour name: "danger" / "warning" highlight things that need attention.
public record KpiCard(string Label, string Value, string? Hint = null, string Tone = "");

// One doctor's appointments split by outcome.
public record DoctorAppointmentRow(string Doctor, bool Active, int Upcoming, int Completed, int Cancelled)
{
    public int Total => Upcoming + Completed + Cancelled;
    public int CancellationRate => Total == 0 ? 0 : (int)Math.Round(Cancelled * 100.0 / Total);
}

public class DashboardViewModel
{
    public List<KpiCard> Cards { get; set; } = [];
    public List<DoctorAppointmentRow> AppointmentsPerDoctor { get; set; } = [];
    public List<StatRow> AppointmentsByStatus { get; set; } = [];
    public List<StatRow> VisitsByMonth { get; set; } = [];
    public List<StatRow> PatientsPerDoctor { get; set; } = [];
    public List<StatRow> Treatments { get; set; } = [];
    public List<StatRow> RevenueByMonth { get; set; } = [];
    public List<StatRow> InquiriesByStatus { get; set; } = [];
}
