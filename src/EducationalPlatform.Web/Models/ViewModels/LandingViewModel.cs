namespace EducationalPlatform.Web.Models.ViewModels;

/// <summary>Real numbers and cards shown on the public home page.</summary>
public class LandingViewModel
{
    public int CoursesCount { get; set; }
    public int LessonsCount { get; set; }
    public int TeachersCount { get; set; }

    public List<LandingCourseViewModel> Courses { get; set; } = new();
    public List<LandingTeacherViewModel> Teachers { get; set; } = new();
}

public class LandingCourseViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? ThumbnailPath { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public int LessonsCount { get; set; }
}

public class LandingTeacherViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CoursesCount { get; set; }
}

public class TeacherPageViewModel
{
    public string Name { get; set; } = string.Empty;
    public List<LandingCourseViewModel> Courses { get; set; } = new();
}
