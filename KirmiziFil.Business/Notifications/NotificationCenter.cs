using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business.Notifications;

public class NotificationCenter : INotificationCenter
{
    private static readonly TimeSpan KeepFor = TimeSpan.FromDays(90);

    private readonly INotificationRepository _repository;
    private readonly UserManager<AppUser> _users;
    private readonly IPushNotificationService _push;
    private readonly INotificationService _email;
    private readonly ILogger<NotificationCenter> _logger;

    public NotificationCenter(
        INotificationRepository repository,
        UserManager<AppUser> users,
        IPushNotificationService push,
        INotificationService email,
        ILogger<NotificationCenter> logger)
    {
        _repository = repository;
        _users = users;
        _push = push;
        _email = email;
        _logger = logger;
    }

    public async Task NotifyAsync(NotificationRequest request)
    {
        try
        {
            var item = NotificationCatalog.Get(request.Type);
            var users = await _users.Users.AsNoTracking().ToListAsync();
            var adminIds = (await _users.GetUsersInRoleAsync(AppRoles.Admin)).Select(u => u.Id).ToHashSet();

            var recipients = (request.UserIds is { } ids
                    ? users.Where(u => ids.Contains(u.Id))
                    : users.Where(u => NotificationCatalog.AppliesTo(item, adminIds.Contains(u.Id), u.Permissions)))
                .Where(u => u.Id != request.ExceptUserId && !IsDeactivated(u))
                .ToList();

            if (recipients.Count == 0)
            {
                return;
            }

            var preferences = (await _repository.GetPreferencesAsync(recipients.Select(u => u.Id)))
                .Where(p => p.Type == request.Type)
                .ToDictionary(p => p.UserId, p => p.Channels);

            var title = Limit(request.Title, 200);
            var body = Limit(request.Body, 500);
            var url = string.IsNullOrWhiteSpace(request.Url) ? "/admin" : Limit(request.Url, 300);
            var panel = new List<AppNotification>();

            foreach (var user in recipients)
            {
                var channels = preferences.TryGetValue(user.Id, out var chosen) ? chosen : item.Default;

                if (channels.HasFlag(NotificationChannels.Panel))
                {
                    panel.Add(new AppNotification
                    {
                        UserId = user.Id,
                        Type = request.Type,
                        Title = title,
                        Body = body,
                        Url = url,
                        CreatedAt = DateTime.Now
                    });
                }

                if (channels.HasFlag(NotificationChannels.Push))
                {
                    await _push.SendToUserAsync(user.Id, new PushPayloadDto(title, body, url, request.Tag));
                }

                if (channels.HasFlag(NotificationChannels.Email) && !string.IsNullOrWhiteSpace(user.Email))
                {
                    await _email.PanelAsync(user.Email, user.DisplayName, title, body, url);
                }
            }

            if (panel.Count > 0)
            {
                await _repository.AddRangeAsync(panel);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Bildirim gönderilemedi: {Type}", request.Type);
        }
    }

    public Task<int> CountUnreadAsync(int userId) => _repository.CountUnreadAsync(userId);

    public async Task<IReadOnlyList<AppNotificationDto>> GetLatestAsync(int userId, int count = 100)
    {
        return (await _repository.GetLatestAsync(userId, count))
            .Select(n => new AppNotificationDto
            {
                Id = n.Id,
                Type = n.Type,
                Title = n.Title,
                Body = n.Body,
                Url = n.Url,
                CreatedAt = n.CreatedAt,
                IsRead = n.ReadAt is not null
            })
            .ToList();
    }

    public async Task<string?> OpenAsync(int userId, int id)
    {
        var notification = await _repository.MarkReadAsync(userId, id);

        if (notification is null)
        {
            return null;
        }

        // Yalnızca panel içi adreslere yönlendir (dışarıya açılan yönlendirme olmasın).
        return notification.Url.StartsWith("/admin", StringComparison.OrdinalIgnoreCase) ? notification.Url : "/admin";
    }

    public Task MarkAllReadAsync(int userId) => _repository.MarkAllReadAsync(userId);

    public async Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferencesAsync(int userId)
    {
        var user = await _users.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return Array.Empty<NotificationPreferenceDto>();
        }

        var isAdmin = await _users.IsInRoleAsync(user, AppRoles.Admin);
        var saved = (await _repository.GetPreferencesAsync(new[] { userId })).ToDictionary(p => p.Type, p => p.Channels);

        return NotificationCatalog.Items
            .Where(i => NotificationCatalog.AppliesTo(i, isAdmin, user.Permissions))
            .Select(i => new NotificationPreferenceDto
            {
                Type = i.Type,
                Name = i.Name,
                Description = i.Description,
                Channels = saved.TryGetValue(i.Type, out var c) ? c : i.Default
            })
            .ToList();
    }

    public async Task SavePreferencesAsync(int userId, IReadOnlyDictionary<NotificationType, NotificationChannels> channels)
    {
        var allowed = (await GetPreferencesAsync(userId)).Select(p => p.Type).ToHashSet();
        var clean = channels
            .Where(c => allowed.Contains(c.Key))
            .ToDictionary(c => c.Key, c => c.Value & (NotificationChannels.Panel | NotificationChannels.Push | NotificationChannels.Email));

        await _repository.SavePreferencesAsync(userId, clean);
    }

    public Task<int> CleanupAsync() => _repository.DeleteOlderThanAsync(DateTime.Now - KeepFor);

    private static bool IsDeactivated(AppUser user) => user.LockoutEnd.HasValue && user.LockoutEnd.Value.Year >= 9999;

    private static string Limit(string value, int max)
    {
        value = (value ?? "").Trim();
        return value.Length <= max ? value : value[..(max - 1)] + "…";
    }
}
