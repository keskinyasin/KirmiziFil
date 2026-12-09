using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _context;

    public NotificationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddRangeAsync(IEnumerable<AppNotification> notifications)
    {
        _context.AppNotifications.AddRange(notifications);
        await _context.SaveChangesAsync();
    }

    public Task<int> CountUnreadAsync(int userId)
    {
        return _context.AppNotifications.CountAsync(n => n.UserId == userId && n.ReadAt == null);
    }

    public Task<List<AppNotification>> GetLatestAsync(int userId, int count)
    {
        return _context.AppNotifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Take(count)
            .ToListAsync();
    }

    public async Task<AppNotification?> MarkReadAsync(int userId, int id)
    {
        var notification = await _context.AppNotifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

        if (notification is not null && notification.ReadAt is null)
        {
            notification.ReadAt = DateTime.Now;
            await _context.SaveChangesAsync();
        }

        return notification;
    }

    public Task MarkAllReadAsync(int userId)
    {
        return _context.AppNotifications
            .Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, DateTime.Now));
    }

    public Task<int> DeleteOlderThanAsync(DateTime before)
    {
        return _context.AppNotifications.Where(n => n.CreatedAt < before).ExecuteDeleteAsync();
    }

    public Task<List<NotificationPreference>> GetPreferencesAsync(IEnumerable<int> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return _context.NotificationPreferences.AsNoTracking().Where(p => ids.Contains(p.UserId)).ToListAsync();
    }

    public async Task SavePreferencesAsync(int userId, IReadOnlyDictionary<NotificationType, NotificationChannels> channels)
    {
        var existing = await _context.NotificationPreferences.Where(p => p.UserId == userId).ToListAsync();

        foreach (var (type, value) in channels)
        {
            var row = existing.FirstOrDefault(p => p.Type == type);

            if (row is null)
            {
                _context.NotificationPreferences.Add(new NotificationPreference { UserId = userId, Type = type, Channels = value });
            }
            else
            {
                row.Channels = value;
            }
        }

        await _context.SaveChangesAsync();
    }
}
