using KirmiziFil.Dto;

namespace KirmiziFil.Business.Notifications;

/// <summary>E-postalarda kullanılan atölye/etkinlik bilgisi.</summary>
public sealed record ActivityInfo(
    RegistrationTarget Target,
    int Id,
    string Title,
    string PublicPath,
    DateTime? StartsAt,
    string? Location,
    bool IsCourse = false)
{
    public string Noun => ActivityKinds.Noun(Target, IsCourse);

    /// <summary>Panel adresindeki tür: "atolyeler", "kurslar" ya da "etkinlikler".</summary>
    public string AdminSlug => ActivityKinds.AdminSlug(Target, IsCourse);

    public static ActivityInfo From(RegistrationListDto list) =>
        new(list.Target, list.TargetId, list.Title, list.PublicPath, list.StartsAt, list.Location, list.IsCourse);
}
