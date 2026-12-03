using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Admin;

namespace EducationalPlatform.Web.Services;

public interface IAdminService
{
    Task<AdminDashboardViewModel> GetDashboardStatsAsync();
    Task<AdminReportsViewModel> GetReportsAsync();
    Task<List<AdminCourseListItemViewModel>> GetCoursesAsync();
    Task<(bool Success, string Message)> ToggleCourseVisibilityAsync(int courseId);
    Task<(bool Success, string Message)> DeleteCourseAsync(int courseId);
    Task<List<TeacherListItemViewModel>> GetTeachersAsync();
    Task<(bool Success, IEnumerable<string> Errors)> CreateTeacherAsync(CreateTeacherViewModel model);
    Task<(bool Success, string Message)> ToggleTeacherStatusAsync(int teacherId);
    Task<List<PaymentRequest>> GetPaymentRequestsAsync(PaymentStatus? status = null);

    /// <summary>The stored receipt image of a payment request, or null if there is none.</summary>
    Task<ReceiptFile?> GetReceiptFileAsync(int paymentRequestId);
    Task<(bool Success, string Message)> ApprovePaymentAsync(int paymentRequestId, int adminId);
    Task<(bool Success, string Message)> RejectPaymentAsync(int paymentRequestId, int adminId, string rejectionReason);
    Task<List<ParentListItemViewModel>> GetParentsAsync();
    Task<(CreateParentViewModel Model, int? ExistingParentId)> PrepareCreateParentAsync(int? studentId);
    Task<(bool Success, IEnumerable<string> Errors, int? ParentId)> CreateParentAsync(CreateParentViewModel model, int adminId);
    Task<ParentDetailsViewModel?> GetParentDetailsAsync(int parentId, int? preselectedStudentId = null);
    Task<(bool Success, string Message)> LinkStudentAsync(int parentId, int studentId, int adminId);
    Task<(bool Success, string Message)> UnlinkStudentAsync(int parentId, int studentId);
    Task<(bool Success, string Message)> ToggleParentStatusAsync(int parentId);
    Task<StudentListViewModel> GetStudentsAsync(string? search, string? status, int page);
    Task<StudentDetailsViewModel?> GetStudentDetailsAsync(int studentId);
    Task<EditStudentViewModel?> GetEditStudentAsync(int studentId);
    Task<(bool Success, IEnumerable<string> Errors)> UpdateStudentAsync(EditStudentViewModel model);
    Task<(bool Success, string Message)> ToggleStudentStatusAsync(int studentId);
    Task<(bool Success, string Message)> DeleteStudentAsync(int studentId);
    Task<(bool Success, string Message)> RestoreStudentAsync(int studentId);
    Task<List<PendingUserViewModel>> GetPendingUsersAsync();
    Task<(bool Success, string Message)> ApproveUserAsync(int userId);
    Task<(bool Success, string Message)> RejectUserAsync(int userId);
}
