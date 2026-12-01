using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Repositories;

public class StudentCourseRepository : IStudentCourseRepository
{
    private readonly ApplicationDbContext _context;

    public StudentCourseRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // ---------- Catalog ----------

    // Students only ever see published courses.
    public async Task<List<Course>> GetPublishedCoursesAsync()
        => await _context.Courses
            .AsNoTracking()
            .Where(c => c.IsPublished)
            .Include(c => c.Teacher)
            .Include(c => c.Lessons)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

    public async Task<Course?> GetPublishedCourseAsync(int courseId)
        => await _context.Courses
            .AsNoTracking()
            .Include(c => c.Teacher)
            .Include(c => c.Lessons)
            .FirstOrDefaultAsync(c => c.Id == courseId && c.IsPublished);

    // ---------- Student's own state ----------

    public async Task<HashSet<int>> GetEnrolledCourseIdsAsync(int studentId)
    {
        var ids = await _context.Enrollments
            .Where(e => e.StudentId == studentId)
            .Select(e => e.CourseId)
            .ToListAsync();
        return ids.ToHashSet();
    }

    public async Task<List<Enrollment>> GetEnrollmentsAsync(int studentId)
        => await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .Include(e => e.Course).ThenInclude(c => c.Teacher)
            .Include(e => e.Course).ThenInclude(c => c.Lessons)
            .OrderByDescending(e => e.EnrolledAt)
            .ToListAsync();

    public async Task<List<PaymentRequest>> GetPaymentsAsync(int studentId)
        => await _context.PaymentRequests
            .AsNoTracking()
            .Where(p => p.StudentId == studentId)
            .Include(p => p.Course)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

    public async Task<bool> IsEnrolledAsync(int studentId, int courseId)
        => await _context.Enrollments
            .AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId);

    public async Task<bool> HasPendingPaymentAsync(int studentId, int courseId)
        => await _context.PaymentRequests
            .AnyAsync(p => p.StudentId == studentId
                        && p.CourseId == courseId
                        && p.Status == PaymentStatus.Pending);

    public async Task<PaymentRequest?> GetLatestPaymentAsync(int studentId, int courseId)
        => await _context.PaymentRequests
            .AsNoTracking()
            .Where(p => p.StudentId == studentId && p.CourseId == courseId)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync();

    // The database also enforces this with a unique index; checking first lets us show a friendly message.
    public async Task<bool> TransactionExistsAsync(PaymentMethod method, string transactionNumber)
        => await _context.PaymentRequests
            .AnyAsync(p => p.PaymentMethod == method && p.TransactionNumber == transactionNumber);

    public async Task AddPaymentAsync(PaymentRequest payment)
    {
        await _context.PaymentRequests.AddAsync(payment);
        await _context.SaveChangesAsync();
    }

    // ---------- Learning ----------

    public async Task<Course?> GetCourseWithLessonsAsync(int courseId)
        => await _context.Courses
            .AsNoTracking()
            .Include(c => c.Teacher)
            .Include(c => c.Lessons)
            .FirstOrDefaultAsync(c => c.Id == courseId);

    public async Task<Lesson?> GetLessonAsync(int lessonId)
        => await _context.Lessons
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == lessonId);

    public async Task<HashSet<int>> GetCompletedLessonIdsAsync(int studentId, int courseId)
    {
        var ids = await _context.LessonProgress
            .Where(p => p.StudentId == studentId
                     && p.IsCompleted
                     && p.Lesson.CourseId == courseId)
            .Select(p => p.LessonId)
            .ToListAsync();
        return ids.ToHashSet();
    }

    public async Task<Dictionary<int, int>> GetCompletedCountsByCourseAsync(int studentId)
    {
        var courseIds = await _context.LessonProgress
            .Where(p => p.StudentId == studentId && p.IsCompleted)
            .Select(p => p.Lesson.CourseId)
            .ToListAsync();

        return courseIds
            .GroupBy(id => id)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public async Task SetLessonCompletedAsync(int studentId, int lessonId, bool completed)
    {
        var progress = await _context.LessonProgress
            .FirstOrDefaultAsync(p => p.StudentId == studentId && p.LessonId == lessonId);

        if (progress == null)
        {
            if (!completed) return;

            _context.LessonProgress.Add(new LessonProgress
            {
                StudentId = studentId,
                LessonId = lessonId,
                IsCompleted = true,
                CompletedAt = DateTime.UtcNow
            });
        }
        else
        {
            progress.IsCompleted = completed;
            progress.CompletedAt = completed ? DateTime.UtcNow : null;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // A double click created the same progress row first. The result is the same, so nothing to do.
        }
    }
}
