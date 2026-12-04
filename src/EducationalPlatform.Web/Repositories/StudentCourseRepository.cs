using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Student;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Repositories;

public class StudentCourseRepository : IStudentCourseRepository
{
    private readonly ApplicationDbContext _context;

    public StudentCourseRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<CatalogCourseViewModel>> GetCatalogAsync(int studentId)
        => await _context.Courses
            .AsNoTracking()
            .Where(c => c.IsPublished && !c.IsHiddenByAdmin)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CatalogCourseViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                Price = c.Price,
                ThumbnailPath = c.ThumbnailPath,
                TeacherName = c.Teacher.FullName,
                LessonsCount = c.Lessons.Count(),
                State = c.Enrollments.Any(e => e.StudentId == studentId)
                    ? CourseAccessState.Enrolled
                    : c.PaymentRequests.Any(p => p.StudentId == studentId && p.Status == PaymentStatus.Pending)
                        ? CourseAccessState.Pending
                        : CourseAccessState.None
            })
            .ToListAsync();

    public async Task<StudentCourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, int studentId)
        => await _context.Courses
            .AsNoTracking()
            .Where(c => c.Id == courseId && c.IsPublished && !c.IsHiddenByAdmin)
            .Select(c => new StudentCourseDetailsViewModel
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                Price = c.Price,
                ThumbnailPath = c.ThumbnailPath,
                TeacherName = c.Teacher.FullName,
                State = c.Enrollments.Any(e => e.StudentId == studentId)
                    ? CourseAccessState.Enrolled
                    : c.PaymentRequests.Any(p => p.StudentId == studentId && p.Status == PaymentStatus.Pending)
                        ? CourseAccessState.Pending
                        : CourseAccessState.None,
                LastRejectionReason = c.PaymentRequests
                    .Where(p => p.StudentId == studentId && p.Status == PaymentStatus.Rejected)
                    .OrderByDescending(p => p.CreatedAt)
                    .Select(p => p.RejectionReason)
                    .FirstOrDefault(),
                Lessons = c.Lessons
                    .OrderBy(l => l.OrderIndex)
                    .ThenBy(l => l.Id)
                    .Select(l => new CourseLessonTitleViewModel
                    {
                        OrderIndex = l.OrderIndex,
                        Title = l.Title
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

    public async Task<Course?> GetPublishedCourseAsync(int courseId)
        => await _context.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId && c.IsPublished && !c.IsHiddenByAdmin);

    public async Task<bool> IsEnrolledAsync(int studentId, int courseId)
        => await _context.Enrollments.AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId);

    public async Task<bool> HasPendingRequestAsync(int studentId, int courseId)
        => await _context.PaymentRequests.AnyAsync(p =>
            p.StudentId == studentId && p.CourseId == courseId && p.Status == PaymentStatus.Pending);

    public async Task<bool> TransactionExistsAsync(PaymentMethod method, string transactionNumber)
        => await _context.PaymentRequests.AnyAsync(p =>
            p.PaymentMethod == method && p.TransactionNumber == transactionNumber);

    public async Task<PaymentSaveResult> AddPaymentRequestAsync(PaymentRequest request)
    {
        try
        {
            _context.PaymentRequests.Add(request);
            await _context.SaveChangesAsync();
            return PaymentSaveResult.Saved;
        }
        catch (DbUpdateException ex) when (UniqueViolation.Is(ex))
        {
            // A duplicate that slipped past the service pre-checks (two requests at the same moment)
            // is stopped here by a unique index, which is the final authority.
            _context.Entry(request).State = EntityState.Detached;
            return UniqueViolation.IsPendingRequestIndex(ex)
                ? PaymentSaveResult.DuplicatePendingRequest
                : PaymentSaveResult.DuplicateTransaction;
        }
    }

    public async Task<FreeEnrollResult> EnrollFreeAsync(int studentId, int courseId)
    {
        var enrollment = new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            PaymentRequestId = null,
            EnrolledAt = DateTime.UtcNow
        };

        try
        {
            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync();
            return FreeEnrollResult.Enrolled;
        }
        catch (DbUpdateException ex) when (UniqueViolation.Is(ex))
        {
            // The unique index on (StudentId, CourseId): a double click enrolled the student a moment earlier.
            _context.Entry(enrollment).State = EntityState.Detached;
            return FreeEnrollResult.AlreadyEnrolled;
        }
    }

    public async Task<List<MyPaymentViewModel>> GetMyPaymentsAsync(int studentId)
        => await _context.PaymentRequests
            .AsNoTracking()
            .Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new MyPaymentViewModel
            {
                Id = p.Id,
                CourseId = p.CourseId,
                CourseTitle = p.Course.Title,
                Amount = p.Amount,
                PaymentMethod = p.PaymentMethod,
                TransactionNumber = p.TransactionNumber,
                Status = p.Status,
                RejectionReason = p.RejectionReason,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();
}
