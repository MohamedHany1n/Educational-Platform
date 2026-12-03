using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.ViewModels.Student;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Repositories;

public class StudentLearningRepository : IStudentLearningRepository
{
    private readonly ApplicationDbContext _context;

    public StudentLearningRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<MyCourseViewModel>> GetMyCoursesAsync(int studentId)
        => await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new MyCourseViewModel
            {
                CourseId = e.CourseId,
                Title = e.Course.Title,
                TeacherName = e.Course.Teacher.FullName,
                ThumbnailPath = e.Course.ThumbnailPath,
                TotalLessons = e.Course.Lessons.Count(),
                CompletedLessons = e.Student.LessonProgress
                    .Count(lp => lp.IsCompleted && lp.Lesson.CourseId == e.CourseId)
            })
            .ToListAsync();

    public async Task<LearnViewModel?> GetLearnAsync(int studentId, int courseId, int? lessonId)
    {
        // Access is decided first: only an enrolled student gets anything (not even lesson titles).
        // An enrolled student keeps access even if the teacher later unpublishes the course.
        var course = await _context.Courses
            .AsNoTracking()
            .Where(c => c.Id == courseId && c.Enrollments.Any(e => e.StudentId == studentId))
            .Select(c => new { c.Id, c.Title })
            .FirstOrDefaultAsync();
        if (course == null) return null;

        var lessons = await _context.Lessons
            .AsNoTracking()
            .Where(l => l.CourseId == courseId)
            .OrderBy(l => l.OrderIndex)
            .ThenBy(l => l.Id)
            .Select(l => new LearnLessonItemViewModel
            {
                Id = l.Id,
                OrderIndex = l.OrderIndex,
                Title = l.Title,
                IsCompleted = l.Progress.Any(p => p.StudentId == studentId && p.IsCompleted)
            })
            .ToListAsync();

        var model = new LearnViewModel
        {
            CourseId = course.Id,
            CourseTitle = course.Title,
            Lessons = lessons
        };

        if (lessons.Count == 0) return model;

        // Default lesson: the first one not finished yet (or the first one if everything is done).
        int currentIndex;
        if (lessonId.HasValue)
        {
            currentIndex = lessons.FindIndex(l => l.Id == lessonId.Value);
            if (currentIndex < 0) return null;
        }
        else
        {
            currentIndex = lessons.FindIndex(l => !l.IsCompleted);
            if (currentIndex < 0) currentIndex = 0;
        }

        var current = lessons[currentIndex];
        var content = await _context.Lessons
            .AsNoTracking()
            .Where(l => l.Id == current.Id)
            .Select(l => new { l.Description, l.VideoUrl })
            .FirstAsync();

        model.CurrentLessonId = current.Id;
        model.CurrentTitle = current.Title;
        model.CurrentDescription = content.Description;
        model.CurrentVideoUrl = content.VideoUrl;
        model.CurrentIsCompleted = current.IsCompleted;
        model.PreviousLessonId = currentIndex > 0 ? lessons[currentIndex - 1].Id : null;
        model.NextLessonId = currentIndex < lessons.Count - 1 ? lessons[currentIndex + 1].Id : null;
        return model;
    }

    public async Task<bool> SetLessonCompletedAsync(int studentId, int courseId, int lessonId, bool completed)
    {
        // The lesson must belong to this course AND the student must be enrolled in it.
        var allowed = await _context.Lessons.AnyAsync(l =>
            l.Id == lessonId &&
            l.CourseId == courseId &&
            l.Course.Enrollments.Any(e => e.StudentId == studentId));
        if (!allowed) return false;

        var completedAt = completed ? DateTime.UtcNow : (DateTime?)null;

        Task<int> UpdateExistingAsync() => _context.LessonProgress
            .Where(p => p.StudentId == studentId && p.LessonId == lessonId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.IsCompleted, completed)
                .SetProperty(p => p.CompletedAt, completedAt));

        if (await UpdateExistingAsync() > 0) return true;

        // No row yet: nothing to undo; otherwise create it.
        if (!completed) return true;

        try
        {
            _context.LessonProgress.Add(new LessonProgress
            {
                StudentId = studentId,
                LessonId = lessonId,
                IsCompleted = true,
                CompletedAt = completedAt
            });
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // A double click inserted the same (student, lesson) row a moment earlier;
            // the primary key rejected this one, so just update that row instead.
            _context.ChangeTracker.Clear();
            await UpdateExistingAsync();
        }

        return true;
    }
}
