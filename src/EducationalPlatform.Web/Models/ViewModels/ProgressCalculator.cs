namespace EducationalPlatform.Web.Models.ViewModels;

public static class ProgressCalculator
{
    /// <summary>Progress % = completed lessons / total lessons x 100 (0 when the course has no lessons).</summary>
    public static int Percent(int completedLessons, int totalLessons)
        => totalLessons <= 0 ? 0 : (int)Math.Round(completedLessons * 100.0 / totalLessons);
}
