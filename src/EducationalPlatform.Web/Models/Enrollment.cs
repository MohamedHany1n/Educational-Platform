namespace EducationalPlatform.Web.Models;

/// <summary>
/// Gives the student access to a course. Created when the admin approves a payment request,
/// or directly (with no payment request) when the student joins a free course.
/// </summary>
public class Enrollment
{
    public int Id { get; set; }

    public int StudentId { get; set; }
    public ApplicationUser Student { get; set; } = null!;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    /// <summary>The approved payment that created this enrollment. Null for a free course.</summary>
    public int? PaymentRequestId { get; set; }
    public PaymentRequest? PaymentRequest { get; set; }

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
}
