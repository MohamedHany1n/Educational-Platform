namespace EducationalPlatform.Web.Models.ViewModels.Student;

/// <summary>A course the student is enrolled in, with progress.</summary>
public class MyCourseViewModel
{
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public DateTime EnrolledAt { get; set; }
    public int TotalLessons { get; set; }
    public int CompletedLessons { get; set; }

    public int Percent => TotalLessons == 0 ? 0 : (int)Math.Round(CompletedLessons * 100.0 / TotalLessons);
}
