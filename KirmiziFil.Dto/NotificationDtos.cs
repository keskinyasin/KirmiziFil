using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

public class AppNotificationDto
{
    public int Id { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}

public class NotificationPreferenceDto
{
    public NotificationType Type { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public NotificationChannels Channels { get; set; }
}

/// <summary>
/// Gönderilecek bildirim. UserIds verilirse yalnızca onlara (kişisel bildirim);
/// verilmezse türün hedef kitlesine (rol ve izinlere göre) gider.
/// </summary>
public record NotificationRequest(
    NotificationType Type,
    string Title,
    string Body,
    string Url,
    string? Tag = null,
    IReadOnlyCollection<int>? UserIds = null,
    int? ExceptUserId = null);
