using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Student;
using EducationalPlatform.Web.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Services;

public class StudentCourseService : IStudentCourseService
{
    private static readonly string[] AllowedReceiptExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxReceiptBytes = 5 * 1024 * 1024;

    private readonly IStudentCourseRepository _repo;
    private readonly IWebHostEnvironment _env;
    private readonly INotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentCourseService(
        IStudentCourseRepository repo,
        IWebHostEnvironment env,
        INotificationService notificationService,
        UserManager<ApplicationUser> userManager)
    {
        _repo = repo;
        _env = env;
        _notificationService = notificationService;
        _userManager = userManager;
    }

    // ---------- Catalog ----------

    public async Task<List<CourseCardViewModel>> GetCatalogAsync(int studentId)
    {
        var courses = await _repo.GetPublishedCoursesAsync();
        var enrolledIds = await _repo.GetEnrolledCourseIdsAsync(studentId);
        var payments = await _repo.GetPaymentsAsync(studentId); // newest first

        return courses.Select(c => new CourseCardViewModel
        {
            Id = c.Id,
            Title = c.Title,
            Description = c.Description,
            Price = c.Price,
            ThumbnailPath = c.ThumbnailPath,
            TeacherName = c.Teacher.FullName,
            LessonsCount = c.Lessons.Count,
            AccessState = enrolledIds.Contains(c.Id)
                ? CourseAccessState.Enrolled
                : StateFromPayments(payments.Where(p => p.CourseId == c.Id))
        }).ToList();
    }

    public async Task<StudentCourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, int studentId)
    {
        var course = await _repo.GetPublishedCourseAsync(courseId);
        if (course == null) return null;

        var enrolled = await _repo.IsEnrolledAsync(studentId, courseId);
        var latest = await _repo.GetLatestPaymentAsync(studentId, courseId);

        var state = enrolled
            ? CourseAccessState.Enrolled
            : latest == null
                ? CourseAccessState.None
                : latest.Status == PaymentStatus.Pending ? CourseAccessState.Pending
                : latest.Status == PaymentStatus.Rejected ? CourseAccessState.Rejected
                : CourseAccessState.None;

        return new StudentCourseDetailsViewModel
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            Price = course.Price,
            ThumbnailPath = course.ThumbnailPath,
            TeacherName = course.Teacher.FullName,
            AccessState = state,
            RejectionReason = state == CourseAccessState.Rejected ? latest?.RejectionReason : null,
            Lessons = course.Lessons
                .OrderBy(l => l.OrderIndex).ThenBy(l => l.Id)
                .Select(l => new CourseOutlineLessonViewModel
                {
                    OrderIndex = l.OrderIndex,
                    Title = l.Title,
                    Description = l.Description
                }).ToList()
        };
    }

    // ---------- Enrollment request (payment) ----------

    public async Task<(EnrollCourseViewModel? Model, string? Error)> GetEnrollFormAsync(int courseId, int studentId)
    {
        var course = await _repo.GetPublishedCourseAsync(courseId);
        if (course == null) return (null, null);

        if (await _repo.IsEnrolledAsync(studentId, courseId))
            return (null, "أنت مشترك بالفعل في هذا الكورس.");

        if (await _repo.HasPendingPaymentAsync(studentId, courseId))
            return (null, "لديك طلب اشتراك قيد المراجعة لهذا الكورس بالفعل.");

        return (new EnrollCourseViewModel
        {
            CourseId = course.Id,
            CourseTitle = course.Title,
            Price = course.Price
        }, null);
    }

    public async Task FillEnrollDisplayAsync(EnrollCourseViewModel model)
    {
        var course = await _repo.GetPublishedCourseAsync(model.CourseId);
        if (course == null) return;

        model.CourseTitle = course.Title;
        model.Price = course.Price;
    }

    public async Task<(bool Success, string Message)> SubmitEnrollmentAsync(EnrollCourseViewModel model, int studentId)
    {
        var course = await _repo.GetPublishedCourseAsync(model.CourseId);
        if (course == null) return (false, "هذا الكورس غير متاح.");

        if (await _repo.IsEnrolledAsync(studentId, course.Id))
            return (false, "أنت مشترك بالفعل في هذا الكورس.");

        if (await _repo.HasPendingPaymentAsync(studentId, course.Id))
            return (false, "لديك طلب اشتراك قيد المراجعة لهذا الكورس بالفعل.");

        var method = model.PaymentMethod!.Value;
        var transactionNumber = model.TransactionNumber.Trim();

        if (await _repo.TransactionExistsAsync(method, transactionNumber))
            return (false, "رقم العملية هذا مستخدم من قبل. تأكد من الرقم المكتوب على الإيصال.");

        var (ok, receiptPath, error) = await SaveReceiptAsync(model.Receipt!);
        if (!ok) return (false, error!);

        var payment = new PaymentRequest
        {
            StudentId = studentId,
            CourseId = course.Id,
            Amount = course.Price, // the price at the time of the request
            PaymentMethod = method,
            ReceiptImagePath = receiptPath!,
            TransactionNumber = transactionNumber,
            SenderPhoneNumber = string.IsNullOrWhiteSpace(model.SenderPhoneNumber)
                ? null
                : model.SenderPhoneNumber.Trim(),
            Status = PaymentStatus.Pending
        };

        try
        {
            await _repo.AddPaymentAsync(payment);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // The same transaction number was submitted at the same moment.
            DeleteReceiptFile(receiptPath);
            return (false, "رقم العملية هذا مستخدم من قبل. تأكد من الرقم المكتوب على الإيصال.");
        }
        catch
        {
            DeleteReceiptFile(receiptPath);
            throw;
        }

        // The request is saved at this point, so the admins can be told about it.
        await NotifyAdminsOfNewPaymentAsync(studentId, course.Title);

        return (true, "تم إرسال طلب الاشتراك. سيتم تفعيل الكورس بعد مراجعة الإيصال من الإدارة.");
    }

    private async Task NotifyAdminsOfNewPaymentAsync(int studentId, string courseTitle)
    {
        var student = await _userManager.FindByIdAsync(studentId.ToString());
        var studentName = string.IsNullOrWhiteSpace(student?.FullName) ? "طالب" : student.FullName;

        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        foreach (var admin in admins.Where(a => a.IsActive && !a.IsDeleted))
        {
            await _notificationService.CreateAsync(
                admin.Id,
                "طلب دفع جديد",
                $"أرسل الطالب {studentName} إيصال دفع لكورس \"{courseTitle}\" وينتظر مراجعتك.",
                "PaymentSubmitted",
                "/Admin/Payments?status=Pending");
        }
    }

    // ---------- My courses & learning ----------

    public async Task<List<MyCourseViewModel>> GetMyCoursesAsync(int studentId)
    {
        var enrollments = await _repo.GetEnrollmentsAsync(studentId);
        var completed = await _repo.GetCompletedCountsByCourseAsync(studentId);

        return enrollments.Select(e => new MyCourseViewModel
        {
            CourseId = e.CourseId,
            Title = e.Course.Title,
            TeacherName = e.Course.Teacher.FullName,
            ThumbnailPath = e.Course.ThumbnailPath,
            EnrolledAt = e.EnrolledAt,
            TotalLessons = e.Course.Lessons.Count,
            CompletedLessons = Math.Min(
                completed.TryGetValue(e.CourseId, out var count) ? count : 0,
                e.Course.Lessons.Count)
        }).ToList();
    }

    public async Task<LearnCourseViewModel?> GetLearnAsync(int courseId, int? lessonId, int studentId)
    {
        // Access is based on the enrollment (the student paid), not on whether the course is still published.
        if (!await _repo.IsEnrolledAsync(studentId, courseId)) return null;

        var course = await _repo.GetCourseWithLessonsAsync(courseId);
        if (course == null) return null;

        var completedIds = await _repo.GetCompletedLessonIdsAsync(studentId, courseId);
        var ordered = course.Lessons.OrderBy(l => l.OrderIndex).ThenBy(l => l.Id).ToList();

        var model = new LearnCourseViewModel
        {
            CourseId = course.Id,
            CourseTitle = course.Title,
            TeacherName = course.Teacher.FullName,
            Lessons = ordered.Select(l => new LearnLessonItemViewModel
            {
                Id = l.Id,
                OrderIndex = l.OrderIndex,
                Title = l.Title,
                IsCompleted = completedIds.Contains(l.Id)
            }).ToList()
        };

        if (ordered.Count == 0) return model;

        // Requested lesson -> otherwise the first lesson not completed yet -> otherwise the first one.
        var current = ordered.FirstOrDefault(l => l.Id == lessonId)
                      ?? ordered.FirstOrDefault(l => !completedIds.Contains(l.Id))
                      ?? ordered[0];

        var index = ordered.IndexOf(current);

        model.CurrentLesson = new LearnLessonDetailsViewModel
        {
            Id = current.Id,
            Title = current.Title,
            Description = current.Description,
            VideoUrl = current.VideoUrl,
            EmbedUrl = VideoEmbedHelper.GetEmbedUrl(current.VideoUrl),
            IsCompleted = completedIds.Contains(current.Id),
            PreviousLessonId = index > 0 ? ordered[index - 1].Id : null,
            NextLessonId = index < ordered.Count - 1 ? ordered[index + 1].Id : null
        };

        return model;
    }

    public async Task<(bool Success, string Message, int CourseId)> SetLessonCompletedAsync(int lessonId, bool completed, int studentId)
    {
        var lesson = await _repo.GetLessonAsync(lessonId);
        if (lesson == null) return (false, "الدرس غير موجود.", 0);

        // The student must be enrolled in the lesson's course.
        if (!await _repo.IsEnrolledAsync(studentId, lesson.CourseId))
            return (false, "يجب الاشتراك في الكورس أولاً.", lesson.CourseId);

        await _repo.SetLessonCompletedAsync(studentId, lessonId, completed);
        return (true, completed ? "تم تحديد الدرس كمكتمل." : "تم إلغاء إكمال الدرس.", lesson.CourseId);
    }

    // ---------- Payments history ----------

    public async Task<List<PaymentHistoryItemViewModel>> GetMyPaymentsAsync(int studentId)
    {
        var payments = await _repo.GetPaymentsAsync(studentId);
        return payments.Select(p => new PaymentHistoryItemViewModel
        {
            Id = p.Id,
            CourseId = p.CourseId,
            CourseTitle = p.Course.Title,
            Amount = p.Amount,
            PaymentMethod = p.PaymentMethod,
            TransactionNumber = p.TransactionNumber,
            Status = p.Status,
            RejectionReason = p.RejectionReason,
            CreatedAt = p.CreatedAt,
            ReviewedAt = p.ReviewedAt
        }).ToList();
    }

    // ---------- Helpers ----------

    // Payments are passed newest first, so the first one decides the state.
    private static CourseAccessState StateFromPayments(IEnumerable<PaymentRequest> paymentsNewestFirst)
    {
        var latest = paymentsNewestFirst.FirstOrDefault();
        if (latest == null) return CourseAccessState.None;

        return latest.Status switch
        {
            PaymentStatus.Pending => CourseAccessState.Pending,
            PaymentStatus.Rejected => CourseAccessState.Rejected,
            _ => CourseAccessState.None
        };
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is SqlException { Number: 2601 or 2627 };

    // Saves the receipt under wwwroot/uploads/receipts with a random name (the admin page shows it from there).
    private async Task<(bool Ok, string? FilePath, string? Error)> SaveReceiptAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedReceiptExtensions.Contains(extension) || file.Length == 0 || file.Length > MaxReceiptBytes)
            return (false, null, "صورة الإيصال يجب أن تكون JPG أو PNG أو WEBP وبحد أقصى 5 ميجا.");

        // Do not trust the extension alone: check the real file signature too.
        await using (var probe = file.OpenReadStream())
        {
            if (!await HasImageSignatureAsync(probe))
                return (false, null, "الملف المرفوع ليس صورة صالحة.");
        }

        var folder = Path.Combine(_env.WebRootPath, "uploads", "receipts");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return (true, $"/uploads/receipts/{fileName}", null);
    }

    private static async Task<bool> HasImageSignatureAsync(Stream stream)
    {
        var header = new byte[12];
        var read = 0;
        while (read < header.Length)
        {
            var n = await stream.ReadAsync(header.AsMemory(read, header.Length - read));
            if (n == 0) break;
            read += n;
        }
        if (read < 12) return false;

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                 && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
        var isWebp = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46   // RIFF
                  && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50; // WEBP

        return isJpeg || isPng || isWebp;
    }

    // Only touches files inside uploads/receipts.
    private void DeleteReceiptFile(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith("/uploads/receipts/")) return;

        try
        {
            var fullPath = Path.Combine(_env.WebRootPath, "uploads", "receipts", Path.GetFileName(webPath));
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
        catch (IOException)
        {
            // A leftover file is harmless; never fail the request because of it.
        }
    }
}
