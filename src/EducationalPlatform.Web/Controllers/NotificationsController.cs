using System.Security.Claims;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EducationalPlatform.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return View(await _notifications.GetLatestAsync(userId));
    }

    // Opens one notification: marks it read, then goes to the page it points to.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var notification = await _notifications.MarkReadAsync(userId, id);
        if (notification == null) return NotFound();

        // Only local links are followed, so a notification can never send the user to another site.
        if (!string.IsNullOrEmpty(notification.Link) && Url.IsLocalUrl(notification.Link))
            return LocalRedirect(notification.Link);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        await _notifications.MarkAllReadAsync(userId);
        return RedirectToAction(nameof(Index));
    }

    private bool TryGetUserId(out int userId)
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
