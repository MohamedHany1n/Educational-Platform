namespace EducationalPlatform.Web.Models;

public class Course
{
    public int Id { get; set; }

    public int TeacherId { get; set; }
    public ApplicationUser Teacher { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ThumbnailPath { get; set; }
    public bool IsPublished { get; set; }

    /// <summary>Set by an admin to hide the course from the catalog. A teacher cannot publish it again until the admin shows it.</summary>
    public bool IsHiddenByAdmin { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public ICollection<Exam> Exams { get; set; } = new List<Exam>();
    public ICollection<PaymentRequest> PaymentRequests { get; set; } = new List<PaymentRequest>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
