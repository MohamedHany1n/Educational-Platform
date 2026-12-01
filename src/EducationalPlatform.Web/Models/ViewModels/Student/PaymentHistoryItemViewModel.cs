using EducationalPlatform.Web.Models.Enums;

namespace EducationalPlatform.Web.Models.ViewModels.Student;

public class PaymentHistoryItemViewModel
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
