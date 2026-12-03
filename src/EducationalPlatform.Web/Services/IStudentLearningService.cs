using EducationalPlatform.Web.Models.ViewModels.Student;

namespace EducationalPlatform.Web.Services;

public interface IStudentLearningService
{
    Task<List<MyCourseViewModel>> GetMyCoursesAsync(int studentId);
    Task<LearnViewModel?> GetLearnAsync(int studentId, int courseId, int? lessonId);
    Task<(bool Success, string Message)> SetLessonCompletedAsync(int studentId, int courseId, int lessonId, bool completed);
}
