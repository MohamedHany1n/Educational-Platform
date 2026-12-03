using System.Security.Claims;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EducationalPlatform.Web.Controllers;

[Authorize(Roles = "Student")]
public class StudentLearningController : Controller
{
    private readonly IStudentLearningService _service;

    public StudentLearningController(IStudentLearningService service)
    {
        _service = service;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> MyCourses()
        => View(await _service.GetMyCoursesAsync(CurrentUserId));

    // /StudentLearning/Learn/5 opens course 5 at the first unfinished lesson;
    // /StudentLearning/Learn/5?lessonId=12 opens a specific lesson.
    [HttpGet]
    public async Task<IActionResult> Learn(int id, int? lessonId)
    {
        var model = await _service.GetLearnAsync(CurrentUserId, id, lessonId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCompleted(int courseId, int lessonId, bool completed)
    {
        var (success, message) = await _service.SetLessonCompletedAsync(CurrentUserId, courseId, lessonId, completed);
        if (!success) return NotFound();

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Learn), new { id = courseId, lessonId });
    }
}
