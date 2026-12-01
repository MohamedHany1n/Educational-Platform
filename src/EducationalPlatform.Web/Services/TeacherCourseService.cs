using EducationalPlatform.Web.Models;
using EducationalPlatform.Web.Models.ViewModels.Teacher;
using EducationalPlatform.Web.Repositories;

namespace EducationalPlatform.Web.Services;

public class TeacherCourseService : ITeacherCourseService
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxThumbnailBytes = 2 * 1024 * 1024;

    private readonly ITeacherCourseRepository _repo;
    private readonly IWebHostEnvironment _env;
    private readonly INotificationService _notificationService;

    public TeacherCourseService(
        ITeacherCourseRepository repo,
        IWebHostEnvironment env,
        INotificationService notificationService)
    {
        _repo = repo;
        _env = env;
        _notificationService = notificationService;
    }

    public async Task<List<CourseListItemViewModel>> GetMyCoursesAsync(int teacherId)
    {
        var courses = await _repo.GetCoursesByTeacherAsync(teacherId);
        return courses.Select(c => new CourseListItemViewModel
        {
            Id = c.Id,
            Title = c.Title,
            Price = c.Price,
            IsPublished = c.IsPublished,
            CreatedAt = c.CreatedAt,
            LessonsCount = c.Lessons.Count,
            EnrollmentsCount = c.Enrollments.Count
        }).ToList();
    }

    public async Task<CourseFormViewModel?> GetForEditAsync(int id, int teacherId)
    {
        var course = await _repo.GetCourseAsync(id, teacherId);
        if (course == null) return null;

        return new CourseFormViewModel
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            Price = course.Price,
            IsPublished = course.IsPublished,
            ThumbnailPath = course.ThumbnailPath
        };
    }

    public async Task<(bool Success, string Message)> CreateAsync(CourseFormViewModel model, int teacherId)
    {
        var course = new Course
        {
            TeacherId = teacherId,
            Title = model.Title.Trim(),
            Description = model.Description?.Trim(),
            Price = model.Price,
            IsPublished = model.IsPublished
        };

        if (model.Thumbnail != null)
        {
            var (ok, filePath, error) = await SaveThumbnailAsync(model.Thumbnail);
            if (!ok) return (false, error!);
            course.ThumbnailPath = filePath;
        }

        await _repo.AddCourseAsync(course);
        return (true, "تم إنشاء الكورس بنجاح.");
    }

    public async Task<(bool Success, string Message)> UpdateAsync(CourseFormViewModel model, int teacherId)
    {
        var course = await _repo.GetCourseAsync(model.Id, teacherId);
        if (course == null) return (false, "الكورس غير موجود.");

        string? oldThumbnail = null;
        if (model.Thumbnail != null)
        {
            var (ok, filePath, error) = await SaveThumbnailAsync(model.Thumbnail);
            if (!ok) return (false, error!);
            oldThumbnail = course.ThumbnailPath;
            course.ThumbnailPath = filePath;
        }

        var wasPublished = course.IsPublished;

        course.Title = model.Title.Trim();
        course.Description = model.Description?.Trim();
        course.Price = model.Price;
        course.IsPublished = model.IsPublished;

        await _repo.SaveChangesAsync();
        DeleteThumbnailFile(oldThumbnail);

        // Only when the course just became published (a normal edit of a published course sends nothing).
        if (!wasPublished && course.IsPublished)
            await NotifyEnrolledStudentsOfPublishAsync(course);

        return (true, "تم تعديل الكورس بنجاح.");
    }

    public async Task<(bool Success, string Message)> DeleteAsync(int id, int teacherId)
    {
        var course = await _repo.GetCourseAsync(id, teacherId);
        if (course == null) return (false, "الكورس غير موجود.");

        if (await _repo.HasDependenciesAsync(id))
            return (false, "لا يمكن حذف كورس عليه اشتراكات أو إيصالات أو امتحانات. ألغِ نشره بدلاً من الحذف.");

        var thumbnail = course.ThumbnailPath;
        await _repo.DeleteCourseAsync(course);
        DeleteThumbnailFile(thumbnail);
        return (true, "تم حذف الكورس.");
    }

    public async Task<(bool Success, string Message)> TogglePublishAsync(int id, int teacherId)
    {
        var course = await _repo.GetCourseAsync(id, teacherId);
        if (course == null) return (false, "الكورس غير موجود.");

        course.IsPublished = !course.IsPublished;
        await _repo.SaveChangesAsync();

        if (course.IsPublished)
            await NotifyEnrolledStudentsOfPublishAsync(course);

        return (true, course.IsPublished ? "تم نشر الكورس." : "تم إلغاء نشر الكورس.");
    }

    // A brand-new course has no enrolled students, so this matters when a course is published again
    // (enrolled students keep their access when a course is unpublished).
    private async Task NotifyEnrolledStudentsOfPublishAsync(Course course)
    {
        var studentIds = await _repo.GetEnrolledStudentIdsAsync(course.Id);

        foreach (var studentId in studentIds)
        {
            await _notificationService.CreateAsync(
                studentId,
                "كورس جديد متاح",
                $"تم نشر الكورس \"{course.Title}\" ويمكنك متابعته الآن.",
                "CoursePublished",
                $"/StudentCourses/Learn/{course.Id}");
        }
    }

    // Deletes an uploaded thumbnail. Only touches files inside uploads/thumbnails.
    private void DeleteThumbnailFile(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith("/uploads/thumbnails/")) return;

        try
        {
            var fullPath = Path.Combine(_env.WebRootPath, "uploads", "thumbnails", Path.GetFileName(webPath));
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
        catch (IOException)
        {
            // A leftover file is harmless; never fail the request because of it.
        }
    }

    private async Task<(bool Ok, string? FilePath, string? Error)> SaveThumbnailAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || file.Length > MaxThumbnailBytes)
            return (false, null, "الصورة لازم تكون JPG أو PNG أو WEBP وبحد أقصى 2 ميجا.");

        var folder = Path.Combine(_env.WebRootPath, "uploads", "thumbnails");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return (true, $"/uploads/thumbnails/{fileName}", null);
    }
}
