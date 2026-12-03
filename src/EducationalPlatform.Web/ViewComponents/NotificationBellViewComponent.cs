using System.Security.Claims;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EducationalPlatform.Web.ViewComponents;

public class NotificationBellViewComponent : ViewComponent
{
    private readonly INotificationService _notifications;

    public NotificationBellViewComponent(INotificationService notifications)
    {
        _notifications = notifications;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var idValue = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var unread = int.TryParse(idValue, out var userId)
            ? await _notifications.CountUnreadAsync(userId)
            : 0;
        return View(unread);
    }
}
