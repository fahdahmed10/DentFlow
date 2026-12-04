namespace App.Models.Entities;

public class ContactInquiry
{
    public int ContactInquiryId { get; set; }
    public string SenderFName { get; set; } = string.Empty;
    public string? SenderMName { get; set; }
    public string SenderLName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "New"; // New, InReview, Resolved
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}