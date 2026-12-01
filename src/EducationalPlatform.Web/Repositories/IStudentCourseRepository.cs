using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;

namespace EducationalPlatform.Web.Repositories;

public interface IStudentCourseRepository
{
    // Catalog
    Task<List<Course>> GetPublishedCoursesAsync();
    Task<Course?> GetPublishedCourseAsync(int courseId);

    // Student's own state
    Task<HashSet<int>> GetEnrolledCourseIdsAsync(int studentId);
    Task<List<Enrollment>> GetEnrollmentsAsync(int studentId);
    Task<List<PaymentRequest>> GetPaymentsAsync(int studentId);
    Task<bool> IsEnrolledAsync(int studentId, int courseId);
    Task<bool> HasPendingPaymentAsync(int studentId, int courseId);
    Task<PaymentRequest?> GetLatestPaymentAsync(int studentId, int courseId);
    Task<bool> TransactionExistsAsync(PaymentMethod method, string transactionNumber);
    Task AddPaymentAsync(PaymentRequest payment);

    // Learning
    Task<Course?> GetCourseWithLessonsAsync(int courseId);
    Task<Lesson?> GetLessonAsync(int lessonId);
    Task<HashSet<int>> GetCompletedLessonIdsAsync(int studentId, int courseId);
    Task<Dictionary<int, int>> GetCompletedCountsByCourseAsync(int studentId);
    Task SetLessonCompletedAsync(int studentId, int lessonId, bool completed);
}
