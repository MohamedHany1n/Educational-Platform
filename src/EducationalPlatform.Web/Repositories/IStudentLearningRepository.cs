using EducationalPlatform.Web.Models.ViewModels.Student;

namespace EducationalPlatform.Web.Repositories;

public interface IStudentLearningRepository
{
    Task<List<MyCourseViewModel>> GetMyCoursesAsync(int studentId);

    /// <summary>Null when the course does not exist, the student is not enrolled, or the lesson is not in the course.</summary>
    Task<LearnViewModel?> GetLearnAsync(int studentId, int courseId, int? lessonId);

    /// <summary>Marks a lesson done (or undone). False when the student has no access to the lesson.</summary>
    Task<bool> SetLessonCompletedAsync(int studentId, int courseId, int lessonId, bool completed);
}
