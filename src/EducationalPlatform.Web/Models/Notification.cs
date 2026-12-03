namespace EducationalPlatform.Web.Models;

/// <summary>A short in-app message for one user (payment reviewed, exam graded...).</summary>
public class Notification
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string Message { get; set; } = string.Empty;

    /// <summary>A page inside the site that the message points to (for example /StudentExams/History).</summary>
    public string? Link { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
