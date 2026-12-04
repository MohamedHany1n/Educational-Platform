namespace EducationalPlatform.Web.Models.ViewModels.Student;

/// <summary>The student's relation to a course.</summary>
public enum CourseAccessState
{
    /// <summary>Not subscribed (a rejected request also counts as not subscribed).</summary>
    None,
    /// <summary>A payment request is waiting for the admin.</summary>
    Pending,
    /// <summary>The admin approved a payment: the student has access.</summary>
    Enrolled
}

public class CatalogCourseViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ThumbnailPath { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public int LessonsCount { get; set; }
    public CourseAccessState State { get; set; }
}

public class CourseLessonTitleViewModel
{
    public int OrderIndex { get; set; }
    public string Title { get; set; } = string.Empty;
}

/// <summary>Public course page. Lesson titles only: video links are never exposed before enrollment.</summary>
public class StudentCourseDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ThumbnailPath { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public CourseAccessState State { get; set; }

    /// <summary>Reason of the student's most recent rejected request for this course, if any.</summary>
    public string? LastRejectionReason { get; set; }

    public List<CourseLessonTitleViewModel> Lessons { get; set; } = new();
}
