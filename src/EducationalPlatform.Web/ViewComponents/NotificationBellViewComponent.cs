
using System.Security.Claims;
using EducationalPlatform.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EducationalPlatform.Web.ViewComponents;

public class NotificationBellViewComponent : ViewComponent
{
    private readonly INotificationService _notificationService;

    public NotificationBellViewComponent(
        INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!int.TryParse(
            HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier),
            out int userId))
        {
            return Content(string.Empty);
        }

        var notifications =
            await _notificationService.GetLatestNotificationsAsync(userId);

        var unreadCount =
            await _notificationService.GetUnreadCountAsync(userId);

        var model = new NotificationBellViewModel
        {
            Notifications = notifications,
            UnreadCount = unreadCount
        };

        return View(model);
    }
}

public class NotificationBellViewModel
{
    public List<EducationalPlatform.Web.Models.Notification> Notifications { get; set; } = new();

    public int UnreadCount { get; set; }
}
