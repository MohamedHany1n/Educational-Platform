using EducationalPlatform.Web.Models.Enums;

namespace EducationalPlatform.Web.Models.ViewModels.Student;

public class StudentCourseDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ThumbnailPath { get; set; }
    public string TeacherName { get; set; } = string.Empty;

    public CourseAccessState AccessState { get; set; }

    /// <summary>Why the last payment request was rejected (only when AccessState is Rejected).</summary>
    public string? RejectionReason { get; set; }

    /// <summary>Lesson titles only. Videos stay hidden until the student is enrolled.</summary>
    public List<CourseOutlineLessonViewModel> Lessons { get; set; } = new();
}

public class CourseOutlineLessonViewModel
{
    public int OrderIndex { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
}
