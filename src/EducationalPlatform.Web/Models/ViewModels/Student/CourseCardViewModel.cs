using EducationalPlatform.Web.Models.Enums;

namespace EducationalPlatform.Web.Models.ViewModels.Student;

/// <summary>One course in the student's catalog.</summary>
public class CourseCardViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ThumbnailPath { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public int LessonsCount { get; set; }
    public CourseAccessState AccessState { get; set; }
}
