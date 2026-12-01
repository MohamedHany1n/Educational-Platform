namespace EducationalPlatform.Web.Models.ViewModels.Student;

/// <summary>The "watch the course" page: lesson list on the side, current lesson in the middle.</summary>
public class LearnCourseViewModel
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;

    public List<LearnLessonItemViewModel> Lessons { get; set; } = new();
    public LearnLessonDetailsViewModel? CurrentLesson { get; set; }

    public int CompletedLessons => Lessons.Count(l => l.IsCompleted);
    public int Percent => Lessons.Count == 0 ? 0 : (int)Math.Round(CompletedLessons * 100.0 / Lessons.Count);
}

public class LearnLessonItemViewModel
{
    public int Id { get; set; }
    public int OrderIndex { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
}

public class LearnLessonDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string VideoUrl { get; set; } = string.Empty;

    /// <summary>Safe player URL for known providers (YouTube/Vimeo). Null means "open the link in a new tab".</summary>
    public string? EmbedUrl { get; set; }

    public bool IsCompleted { get; set; }
    public int? PreviousLessonId { get; set; }
    public int? NextLessonId { get; set; }
}
