using EducationalPlatform.Web.Data;
using EducationalPlatform.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EducationalPlatform.Web.Services;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;

    public NotificationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task NotifyAsync(int userId, string message, string? link = null)
    {
        _context.Notifications.Add(new Notification
        {
            UserId = userId,
            Message = message.Length > 500 ? message[..500] : message,
            Link = link
        });
        await _context.SaveChangesAsync();
    }

    public async Task<List<Notification>> GetLatestAsync(int userId, int take = 50)
        => await _context.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Take(take)
            .ToListAsync();

    public async Task<int> CountUnreadAsync(int userId)
        => await _context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    // Filtering by userId means nobody can read or change another user's notification.
    public async Task<Notification?> MarkReadAsync(int userId, int notificationId)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);
        if (notification == null) return null;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _context.SaveChangesAsync();
        }
        return notification;
    }

    public async Task MarkAllReadAsync(int userId)
        => await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
}
