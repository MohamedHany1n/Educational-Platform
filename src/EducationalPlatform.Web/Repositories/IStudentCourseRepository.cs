using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Student;

namespace EducationalPlatform.Web.Repositories;

public interface IStudentCourseRepository
{
    Task<List<CatalogCourseViewModel>> GetCatalogAsync(int studentId);
    Task<StudentCourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, int studentId);
    Task<Course?> GetPublishedCourseAsync(int courseId);
    Task<bool> IsEnrolledAsync(int studentId, int courseId);
    Task<bool> HasPendingRequestAsync(int studentId, int courseId);
    Task<bool> TransactionExistsAsync(PaymentMethod method, string transactionNumber);

    /// <summary>Saves the request. The unique indexes decide duplicates, so this is safe under simultaneous submissions.</summary>
    Task<PaymentSaveResult> AddPaymentRequestAsync(PaymentRequest request);

    /// <summary>Enrolls the student in a free course (no payment request).</summary>
    Task<FreeEnrollResult> EnrollFreeAsync(int studentId, int courseId);

    Task<List<MyPaymentViewModel>> GetMyPaymentsAsync(int studentId);
}
