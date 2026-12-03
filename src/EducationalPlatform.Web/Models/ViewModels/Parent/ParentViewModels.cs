using EducationalPlatform.Web.Models.Enums;

namespace EducationalPlatform.Web.Models.ViewModels.Parent;

public class ChildSummaryViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int EnrolledCourses { get; set; }
    public int CompletedLessons { get; set; }
}

public class ChildCourseProgressViewModel
{
    public string CourseTitle { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
    public int TotalLessons { get; set; }
    public int CompletedLessons { get; set; }

    public int Percent => ProgressCalculator.Percent(CompletedLessons, TotalLessons);
}

public class ChildExamResultViewModel
{
    public string ExamTitle { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int AttemptNumber { get; set; }
    public AttemptStatus Status { get; set; }
    public decimal? TotalScore { get; set; }
    public decimal MaxScore { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

/// <summary>Read-only report about one child.</summary>
public class ChildReportViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public List<ChildCourseProgressViewModel> Courses { get; set; } = new();
    public List<ChildExamResultViewModel> Exams { get; set; } = new();
}
