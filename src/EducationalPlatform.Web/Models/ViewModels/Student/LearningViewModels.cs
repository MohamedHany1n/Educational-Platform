namespace EducationalPlatform.Web.Models.ViewModels.Student;

public class MyCourseViewModel
{
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public int TotalLessons { get; set; }
    public int CompletedLessons { get; set; }

    // Progress % = completed lessons / total lessons x 100
    public int Percent => ProgressCalculator.Percent(CompletedLessons, TotalLessons);
}

public class LearnLessonItemViewModel
{
    public int Id { get; set; }
    public int OrderIndex { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
}

public class LearnViewModel
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public List<LearnLessonItemViewModel> Lessons { get; set; } = new();

    // The lesson on screen. CurrentLessonId is 0 when the course has no lessons yet.
    public int CurrentLessonId { get; set; }
    public string CurrentTitle { get; set; } = string.Empty;
    public string? CurrentDescription { get; set; }
    public string CurrentVideoUrl { get; set; } = string.Empty;
    public bool CurrentIsCompleted { get; set; }

    /// <summary>Safe embed address when the video is a YouTube link; null means "show a plain link instead".</summary>
    public string? EmbedUrl { get; set; }

    public int? PreviousLessonId { get; set; }
    public int? NextLessonId { get; set; }

    public int TotalLessons => Lessons.Count;
    public int CompletedLessons => Lessons.Count(l => l.IsCompleted);
    public int Percent => ProgressCalculator.Percent(CompletedLessons, TotalLessons);
}
