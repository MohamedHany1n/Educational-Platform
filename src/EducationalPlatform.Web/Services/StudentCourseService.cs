using System.Text.RegularExpressions;
using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Student;
using EducationalPlatform.Web.Repositories;

namespace EducationalPlatform.Web.Services;

public class StudentCourseService : IStudentCourseService
{
    private const string DuplicateTransactionMessage =
        "رقم العملية ده مستخدم قبل كده مع نفس وسيلة الدفع. راجع الرقم أو تواصل مع الإدارة.";
    private const string AlreadyEnrolledMessage = "أنت مشترك بالفعل في هذا الكورس.";
    private const string PendingRequestMessage = "عندك طلب اشتراك قيد المراجعة لهذا الكورس بالفعل.";
    private const string FreeCourseMessage = "هذا الكورس مجاني، اشترك فيه مباشرة بدون إيصال.";

    // The same Egyptian mobile format used for every phone number in the project.
    private static readonly Regex EgyptianMobile = new(@"^01[0125][0-9]{8}$", RegexOptions.Compiled);

    private readonly IStudentCourseRepository _repo;
    private readonly IReceiptStorage _receipts;

    public StudentCourseService(IStudentCourseRepository repo, IReceiptStorage receipts)
    {
        _repo = repo;
        _receipts = receipts;
    }

    public Task<List<CatalogCourseViewModel>> GetCatalogAsync(int studentId)
        => _repo.GetCatalogAsync(studentId);

    public Task<StudentCourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, int studentId)
        => _repo.GetCourseDetailsAsync(courseId, studentId);

    public async Task<SubscribeViewModel?> GetSubscribeFormAsync(int courseId, int studentId)
    {
        var course = await _repo.GetPublishedCourseAsync(courseId);
        if (course == null) return null;

        return new SubscribeViewModel
        {
            CourseId = course.Id,
            CourseTitle = course.Title,
            Price = course.Price,
            IsFree = course.Price <= 0,
            BlockedReason = await GetBlockedReasonAsync(course, studentId)
        };
    }

    public async Task<(bool Success, string Message)> SubmitPaymentAsync(SubscribeViewModel model, int studentId)
    {
        var course = await _repo.GetPublishedCourseAsync(model.CourseId);
        if (course == null) return (false, "الكورس غير موجود أو غير متاح.");

        var blocked = await GetBlockedReasonAsync(course, studentId);
        if (blocked != null) return (false, blocked);

        if (model.PaymentMethod is not { } method || !Enum.IsDefined(method))
            return (false, "وسيلة الدفع غير صحيحة.");

        // The sender's number is required for every payment method: the admin uses it to match the receipt.
        var senderPhone = model.SenderPhoneNumber?.Trim();
        if (string.IsNullOrEmpty(senderPhone) || !EgyptianMobile.IsMatch(senderPhone))
            return (false, "رقم المحفظة اللي حولت منه مطلوب وبصيغة صحيحة (مثال: 01012345678).");

        // Upper case, so "abc123" and "ABC123" are the same receipt whatever the database collation is.
        var transactionNumber = model.TransactionNumber.Trim().ToUpperInvariant();
        if (await _repo.TransactionExistsAsync(method, transactionNumber))
            return (false, DuplicateTransactionMessage);

        if (model.Receipt == null) return (false, "صورة الإيصال مطلوبة.");

        var (ok, receiptFileName, error) = await _receipts.SaveAsync(model.Receipt);
        if (!ok) return (false, error!);

        var request = new PaymentRequest
        {
            StudentId = studentId,
            CourseId = course.Id,
            // The full course price, read from the database. The student cannot choose the amount.
            Amount = course.Price,
            PaymentMethod = method,
            ReceiptImagePath = receiptFileName!,
            TransactionNumber = transactionNumber,
            SenderPhoneNumber = senderPhone,
            Status = PaymentStatus.Pending
        };

        var result = await _repo.AddPaymentRequestAsync(request);
        if (result != PaymentSaveResult.Saved)
        {
            // The database refused it (a simultaneous duplicate): the saved receipt belongs to no request.
            _receipts.Delete(receiptFileName);
            return (false, result == PaymentSaveResult.DuplicatePendingRequest
                ? PendingRequestMessage
                : DuplicateTransactionMessage);
        }

        return (true, "تم إرسال طلب الاشتراك. هيتم تفعيل الكورس بعد مراجعة الإيصال.");
    }

    public async Task<(bool Success, string Message)> EnrollFreeAsync(int courseId, int studentId)
    {
        var course = await _repo.GetPublishedCourseAsync(courseId);
        if (course == null) return (false, "الكورس غير موجود أو غير متاح.");

        // The price comes from the database: a paid course can never be joined through this path.
        if (course.Price > 0)
            return (false, "هذا الكورس مدفوع، اشترك فيه برفع إيصال الدفع.");

        var result = await _repo.EnrollFreeAsync(studentId, course.Id);
        return result == FreeEnrollResult.Enrolled
            ? (true, "تم اشتراكك في الكورس المجاني. تقدر تبدأ من \"كورساتي\".")
            : (false, AlreadyEnrolledMessage);
    }

    public Task<List<MyPaymentViewModel>> GetMyPaymentsAsync(int studentId)
        => _repo.GetMyPaymentsAsync(studentId);

    /// <summary>Why the student cannot send a payment request right now, or null when they can.</summary>
    private async Task<string?> GetBlockedReasonAsync(Course course, int studentId)
    {
        if (await _repo.IsEnrolledAsync(studentId, course.Id))
            return AlreadyEnrolledMessage;

        if (course.Price <= 0)
            return FreeCourseMessage;

        if (await _repo.HasPendingRequestAsync(studentId, course.Id))
            return PendingRequestMessage;

        return null;
    }
}
