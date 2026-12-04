using EducationalPlatform.Web.Models;

namespace EducationalPlatform.Web.Services;

public interface INotificationService
{
    Task NotifyAsync(int userId, string message, string? link = null);
    Task<List<Notification>> GetLatestAsync(int userId, int take = 50);
    Task<int> CountUnreadAsync(int userId);

    /// <summary>Marks one of the user's own notifications as read. Returns null if it is not theirs.</summary>
    Task<Notification?> MarkReadAsync(int userId, int notificationId);
    Task MarkAllReadAsync(int userId);
}
