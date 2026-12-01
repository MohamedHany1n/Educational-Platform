using System.Security.Claims;
using EducationalPlatform.Web.Models.ViewModels.Student;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EducationalPlatform.Web.Controllers;

[Authorize(Roles = "Student")]
public class StudentCoursesController : Controller
{
    private readonly IStudentCourseService _service;

    public StudentCoursesController(IStudentCourseService service)
    {
        _service = service;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // All published courses.
    [HttpGet]
    public async Task<IActionResult> Index()
        => View(await _service.GetCatalogAsync(CurrentUserId));

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _service.GetCourseDetailsAsync(id, CurrentUserId);
        if (model == null) return NotFound();
        return View(model);
    }

    // ---------- Request enrollment (payment receipt) ----------

    [HttpGet]
    public async Task<IActionResult> Enroll(int id)
    {
        var (model, error) = await _service.GetEnrollFormAsync(id, CurrentUserId);
        if (model == null)
        {
            if (error == null) return NotFound();

            TempData["ErrorMessage"] = error;
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(EnrollCourseViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await _service.FillEnrollDisplayAsync(model);
            return View(model);
        }

        var (success, message) = await _service.SubmitEnrollmentAsync(model, CurrentUserId);
        if (!success)
        {
            await _service.FillEnrollDisplayAsync(model);
            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(MyPayments));
    }

    // ---------- My courses & watching ----------

    [HttpGet]
    public async Task<IActionResult> MyCourses()
        => View(await _service.GetMyCoursesAsync(CurrentUserId));

    [HttpGet]
    public async Task<IActionResult> Learn(int id, int? lessonId)
    {
        var model = await _service.GetLearnAsync(id, lessonId, CurrentUserId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetLessonCompleted(int lessonId, bool completed)
    {
        var (success, message, courseId) = await _service.SetLessonCompletedAsync(lessonId, completed, CurrentUserId);
        if (!success)
        {
            TempData["ErrorMessage"] = message;
            return courseId == 0
                ? RedirectToAction(nameof(MyCourses))
                : RedirectToAction(nameof(Details), new { id = courseId });
        }

        return RedirectToAction(nameof(Learn), new { id = courseId, lessonId });
    }

    // ---------- Payment history ----------

    [HttpGet]
    public async Task<IActionResult> MyPayments()
        => View(await _service.GetMyPaymentsAsync(CurrentUserId));
}
