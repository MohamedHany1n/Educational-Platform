using EducationalPlatform.Web.Models.Enums;

namespace EducationalPlatform.Web.Models.ViewModels.Admin;

/// <summary>FR-27: users count, enrollments per course, requests by status, revenue.</summary>
public class AdminReportsViewModel
{
    public int TotalTeachers { get; set; }
    public int TotalStudents { get; set; }
    public int TotalParents { get; set; }
    public decimal TotalApprovedRevenue { get; set; }
    public Dictionary<PaymentStatus, int> RequestsByStatus { get; set; } = new();
    public List<CourseReportRow> Courses { get; set; } = new();
}

public class CourseReportRow
{
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public int EnrollmentsCount { get; set; }
    public decimal Revenue { get; set; }
}
