using EducationalPlatform.Web.Models.ViewModels.Student;

namespace EducationalPlatform.Web.Services;

public interface IStudentCourseService
{
    Task<List<CatalogCourseViewModel>> GetCatalogAsync(int studentId);
    Task<StudentCourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, int studentId);

    /// <summary>Null when the course does not exist or is not published.</summary>
    Task<SubscribeViewModel?> GetSubscribeFormAsync(int courseId, int studentId);

    Task<(bool Success, string Message)> SubmitPaymentAsync(SubscribeViewModel model, int studentId);

    /// <summary>Joins a free course directly: no receipt and no admin approval.</summary>
    Task<(bool Success, string Message)> EnrollFreeAsync(int courseId, int studentId);
    Task<List<MyPaymentViewModel>> GetMyPaymentsAsync(int studentId);
}
