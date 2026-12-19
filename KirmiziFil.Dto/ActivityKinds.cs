using KirmiziFil.Entities;

namespace KirmiziFil.Dto;

/// <summary>Atölye / kurs / etkinlik için adresler ve adlar tek yerden.</summary>
public static class ActivityKinds
{
    /// <summary>Panel adresindeki tür: "atolyeler", "kurslar" ya da "etkinlikler".</summary>
    public static string AdminSlug(RegistrationTarget target, bool isCourse) =>
        target == RegistrationTarget.Event ? "etkinlikler" : isCourse ? "kurslar" : "atolyeler";

    public static string AdminSlug(ShareTarget target, bool isCourse) => target switch
    {
        ShareTarget.Event => "etkinlikler",
        ShareTarget.Workshop => isCourse ? "kurslar" : "atolyeler",
        _ => "blog"
    };

    /// <summary>Sitedeki sayfa, örn. "/kurslar/seramik-101".</summary>
    public static string PublicPath(WorkshopKind kind, string slug) =>
        (kind == WorkshopKind.Course ? "/kurslar/" : "/atolyeler/") + slug;

    /// <summary>Küçük harfle ad: "atölye", "kurs", "etkinlik".</summary>
    public static string Noun(RegistrationTarget target, bool isCourse) =>
        target == RegistrationTarget.Event ? "etkinlik" : isCourse ? "kurs" : "atölye";

    /// <summary>Taksit metni, örn. "3 × 1.300 TL taksit" (english: "3 × 1.300 TL instalments").</summary>
    public static string? InstallmentText(decimal price, int? installments, bool english = false)
    {
        if (installments is not int n || n < 2 || price <= 0)
        {
            return null;
        }

        return $"{n} × {MoneyFormat.Tl(Math.Ceiling(price / n))} {(english ? "instalments" : "taksit")}";
    }
}
