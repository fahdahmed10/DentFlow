namespace App.Models.Entities;

public class ContactInquiry
{
    public int InquiryId { get; set; }

    public string SenderFname { get; set; } = string.Empty;
    public string SenderMname { get; set; } = string.Empty;
    public string SenderLname { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderPhone { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "New"; // New, InReview, Resolved
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? HandledByUserId { get; set; }
    public ApplicationUser? HandledBy { get; set; }
}
