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

    [HttpGet]
    public async Task<IActionResult> Subscribe(int id)
    {
        var model = await _service.GetSubscribeFormAsync(id, CurrentUserId);
        if (model == null) return NotFound();

        // A free course has no payment form: the course page offers a direct "join" button.
        if (model.IsFree) return RedirectToAction(nameof(Details), new { id });

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Subscribe(int id, SubscribeViewModel model)
    {
        if (id != model.CourseId) return BadRequest();

        if (!ModelState.IsValid) return await RedisplayAsync(model);

        var (success, message) = await _service.SubmitPaymentAsync(model, CurrentUserId);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, message);
            return await RedisplayAsync(model);
        }

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(MyPayments));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnrollFree(int id)
    {
        var (success, message) = await _service.EnrollFreeAsync(id, CurrentUserId);
        if (success)
        {
            TempData["SuccessMessage"] = message;
            return RedirectToAction("MyCourses", "StudentLearning");
        }

        TempData["ErrorMessage"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> MyPayments()
        => View(await _service.GetMyPaymentsAsync(CurrentUserId));

    // The course name and price shown on the form are never posted back, so they are reloaded.
    private async Task<IActionResult> RedisplayAsync(SubscribeViewModel posted)
    {
        var fresh = await _service.GetSubscribeFormAsync(posted.CourseId, CurrentUserId);
        if (fresh == null) return NotFound();

        fresh.PaymentMethod = posted.PaymentMethod;
        fresh.TransactionNumber = posted.TransactionNumber;
        fresh.SenderPhoneNumber = posted.SenderPhoneNumber;
        return View(fresh);
    }
}
