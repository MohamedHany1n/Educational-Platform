using EducationalPlatform.Web.Models.ViewModels.Student;

namespace EducationalPlatform.Web.Services;

public interface IStudentCourseService
{
    Task<List<CourseCardViewModel>> GetCatalogAsync(int studentId);
    Task<StudentCourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, int studentId);

    /// <summary>Returns the empty payment form, or an error when the student cannot request this course right now.</summary>
    Task<(EnrollCourseViewModel? Model, string? Error)> GetEnrollFormAsync(int courseId, int studentId);

    /// <summary>Fills the display-only fields (title, price) again after a failed post.</summary>
    Task FillEnrollDisplayAsync(EnrollCourseViewModel model);

    Task<(bool Success, string Message)> SubmitEnrollmentAsync(EnrollCourseViewModel model, int studentId);

    Task<List<MyCourseViewModel>> GetMyCoursesAsync(int studentId);

    /// <summary>Null when the course does not exist or the student is not enrolled in it.</summary>
    Task<LearnCourseViewModel?> GetLearnAsync(int courseId, int? lessonId, int studentId);

    /// <summary>Returns the course id so the caller can go back to the same page.</summary>
    Task<(bool Success, string Message, int CourseId)> SetLessonCompletedAsync(int lessonId, bool completed, int studentId);

    Task<List<PaymentHistoryItemViewModel>> GetMyPaymentsAsync(int studentId);
}
