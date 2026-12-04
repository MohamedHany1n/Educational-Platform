using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models.Enums;
using EducationalPlatform.Web.Models.ViewModels.Parent;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Repositories;

public class ParentRepository : IParentRepository
{
    private readonly ApplicationDbContext _context;

    public ParentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ChildSummaryViewModel>> GetChildrenAsync(int parentId)
        => await _context.ParentStudents
            .AsNoTracking()
            .Where(ps => ps.ParentId == parentId && !ps.Student.IsDeleted)
            .OrderBy(ps => ps.LinkedAt)
            .Select(ps => new ChildSummaryViewModel
            {
                Id = ps.StudentId,
                FullName = ps.Student.FullName,
                EnrolledCourses = ps.Student.Enrollments.Count(),
                CompletedLessons = ps.Student.LessonProgress.Count(lp => lp.IsCompleted)
            })
            .ToListAsync();

    public async Task<ChildReportViewModel?> GetChildReportAsync(int parentId, int studentId)
    {
        // The link is checked in the same place the data is read, so a parent can never
        // see a student that the admin did not link to this parent account.
        var child = await _context.ParentStudents
            .AsNoTracking()
            .Where(ps => ps.ParentId == parentId && ps.StudentId == studentId && !ps.Student.IsDeleted)
            .Select(ps => new { ps.StudentId, ps.Student.FullName })
            .FirstOrDefaultAsync();
        if (child == null) return null;

        var courses = await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new ChildCourseProgressViewModel
            {
                CourseTitle = e.Course.Title,
                TeacherName = e.Course.Teacher.FullName,
                EnrolledAt = e.EnrolledAt,
                TotalLessons = e.Course.Lessons.Count(),
                CompletedLessons = e.Student.LessonProgress
                    .Count(lp => lp.IsCompleted && lp.Lesson.CourseId == e.CourseId)
            })
            .ToListAsync();

        // Attempts that are still in progress are not results yet, so they are left out.
        var attempts = await _context.ExamAttempts
            .AsNoTracking()
            .Where(a => a.StudentId == studentId && a.Status != AttemptStatus.InProgress)
            .OrderByDescending(a => a.StartedAt)
            .Select(a => new
            {
                a.ExamId,
                ExamTitle = a.Exam.Title,
                CourseTitle = a.Exam.Course.Title,
                a.AttemptNumber,
                a.Status,
                a.TotalScore,
                a.SubmittedAt
            })
            .ToListAsync();

        // The maximum score of each exam is summed in memory: summing decimals in SQL is not
        // supported by every database provider, and an exam has only a handful of questions.
        var examIds = attempts.Select(a => a.ExamId).Distinct().ToList();
        var marks = await _context.Questions
            .AsNoTracking()
            .Where(q => examIds.Contains(q.ExamId))
            .Select(q => new { q.ExamId, q.Marks })
            .ToListAsync();
        var maxScoreByExam = marks
            .GroupBy(q => q.ExamId)
            .ToDictionary(g => g.Key, g => g.Sum(q => q.Marks));

        var exams = attempts
            .Select(a => new ChildExamResultViewModel
            {
                ExamTitle = a.ExamTitle,
                CourseTitle = a.CourseTitle,
                AttemptNumber = a.AttemptNumber,
                Status = a.Status,
                // A score is shown only once the attempt is fully graded.
                TotalScore = a.Status == AttemptStatus.Graded ? a.TotalScore : null,
                MaxScore = maxScoreByExam.GetValueOrDefault(a.ExamId),
                SubmittedAt = a.SubmittedAt
            })
            .ToList();

        return new ChildReportViewModel
        {
            Id = child.StudentId,
            FullName = child.FullName,
            Courses = courses,
            Exams = exams
        };
    }
}
