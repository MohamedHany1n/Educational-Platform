using EducationalPlatform.Web.Models.ViewModels.Student;
using EducationalPlatform.Web.Repositories;

namespace EducationalPlatform.Web.Services;

public class StudentLearningService : IStudentLearningService
{
    private readonly IStudentLearningRepository _repo;

    public StudentLearningService(IStudentLearningRepository repo)
    {
        _repo = repo;
    }

    public Task<List<MyCourseViewModel>> GetMyCoursesAsync(int studentId)
        => _repo.GetMyCoursesAsync(studentId);

    public async Task<LearnViewModel?> GetLearnAsync(int studentId, int courseId, int? lessonId)
    {
        var model = await _repo.GetLearnAsync(studentId, courseId, lessonId);
        if (model != null && model.CurrentLessonId != 0)
        {
            // Defensive: only http(s) links ever reach the page (a "javascript:" link would run code on click).
            if (!VideoUrlHelper.IsHttpUrl(model.CurrentVideoUrl))
                model.CurrentVideoUrl = string.Empty;

            model.EmbedUrl = VideoUrlHelper.GetEmbedUrl(model.CurrentVideoUrl);
        }
        return model;
    }

    public async Task<(bool Success, string Message)> SetLessonCompletedAsync(
        int studentId, int courseId, int lessonId, bool completed)
    {
        var ok = await _repo.SetLessonCompletedAsync(studentId, courseId, lessonId, completed);
        if (!ok) return (false, "الدرس غير موجود أو لا تملك صلاحية الوصول إليه.");

        return (true, completed ? "تم تسجيل إكمال الدرس." : "تم إلغاء إكمال الدرس.");
    }
}
