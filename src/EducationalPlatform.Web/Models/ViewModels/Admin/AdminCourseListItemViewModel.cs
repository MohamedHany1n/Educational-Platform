namespace EducationalPlatform.Web.Models.ViewModels.Admin;

public class AdminCourseListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsPublished { get; set; }
    public bool IsHiddenByAdmin { get; set; }
    public int LessonsCount { get; set; }
    public int EnrollmentsCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
