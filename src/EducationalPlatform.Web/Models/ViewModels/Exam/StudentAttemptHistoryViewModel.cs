namespace EducationalPlatform.Web.Models.ViewModels.Exam;

public class StudentAttemptHistoryViewModel
{
    public int AttemptId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int AttemptNumber { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? TotalScore { get; set; }

    /// <summary>Sum of the marks of every question in the exam (the "out of" number).</summary>
    public decimal TotalMarks { get; set; }
}