namespace App.Models.Entities;

public class Treatment
{
    public int TreatmentId {get; set;} //this is the primary key of our treatment table

    public int VisitId{ get; set;}  //cause treatments belong to a visit, we can have different visits (foreign key)
    public ClinicalVisit Visit {get; set;} = null!;  //this is a navigation property of ef core
    
    public String Procedure {get; set;} = string.Empty;  //stores the name of the procedure

    public int? ToothNumber {get; set;} //we should agree on the dental numbering convention before adding a numerical range constraint

    public string? Notes {get; set;} //this adds information about the procedure
    
    public decimal Cost {get; set;}  //stores the treatment cost
}