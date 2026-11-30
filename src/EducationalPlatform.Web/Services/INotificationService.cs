
using EducationalPlatform.Web.Models;

namespace EducationalPlatform.Web.Services;

public interface INotificationService
{
    Task CreateAsync(
        int userId,
        string title,
        string message,
        string type,
        string? link = null);

    Task<List<Notification>> GetUserNotificationsAsync(int userId);

    Task<List<Notification>> GetLatestNotificationsAsync(int userId, int count = 5);

    Task<int> GetUnreadCountAsync(int userId);

    Task<bool> MarkAsReadAsync(int notificationId, int userId);

    Task MarkAllAsReadAsync(int userId);
}
