using KirmiziFil.Dto;

namespace KirmiziFil.Business.Notifications;

/// <summary>E-postalarda kullanılan atölye/etkinlik bilgisi.</summary>
public sealed record ActivityInfo(
    RegistrationTarget Target,
    int Id,
    string Title,
    string PublicPath,
    DateTime? StartsAt,
    string? Location)
{
    public string Noun => Target == RegistrationTarget.Workshop ? "atölye" : "etkinlik";

    public static ActivityInfo From(RegistrationListDto list) =>
        new(list.Target, list.TargetId, list.Title, list.PublicPath, list.StartsAt, list.Location);
}
