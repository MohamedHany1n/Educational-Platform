using System.Security.Claims;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EducationalPlatform.Web.Controllers;

[Authorize(Roles = "Parent")]
public class ParentController : Controller
{
    private readonly IParentService _service;

    public ParentController(IParentService service)
    {
        _service = service;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index()
        => View(await _service.GetChildrenAsync(CurrentUserId));

    [HttpGet]
    public async Task<IActionResult> Child(int id)
    {
        // Not linked to this parent = same 404 as a student that does not exist.
        var model = await _service.GetChildReportAsync(CurrentUserId, id);
        if (model == null) return NotFound();
        return View(model);
    }
}
