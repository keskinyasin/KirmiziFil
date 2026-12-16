namespace KirmiziFil.Entities;

/// <summary>Atölye ve etkinlik kayıtlarının ortak alanları (panelde aynı ekranla yönetilir).</summary>
public interface IRegistration
{
    int Id { get; set; }
    DateTime CreatedAt { get; set; }
    string FullName { get; set; }

    /// <summary>Panelden elle eklenen kayıtlarda boş olabilir (telefonla gelenler).</summary>
    string? Email { get; set; }

    string? Phone { get; set; }
    string? Note { get; set; }
    RegistrationStatus Status { get; set; }
    DateTime ConsentGivenAt { get; set; }

    /// <summary>"Site" ya da "Panel".</summary>
    string Source { get; set; }

    /// <summary>Yoklama: true geldi, false gelmedi, null işaretlenmedi.</summary>
    bool? Attended { get; set; }

    /// <summary>Durumun son değiştiği an (iptal, sıradan alma…).</summary>
    DateTime? StatusChangedAt { get; set; }

    /// <summary>İptal edildiyse kim: "Visitor" (kendisi, Kayıtlarım'dan) ya da "Panel". Eski iptallerde boş.</summary>
    string? CancelledBy { get; set; }

    /// <summary>Kayıt sırasında sitede seçili dil: "en" ya da boş (Türkçe). E-postalar bu dilde gider.</summary>
    string? Language { get; set; }
}

public static class RegistrationLanguages
{
    public const string English = "en";

    public static bool IsEnglish(IRegistration registration) => registration.Language == English;
}

public static class RegistrationCancellers
{
    public const string Visitor = "Visitor";
    public const string Panel = "Panel";
}

public static class RegistrationSources
{
    public const string Site = "Site";
    public const string Panel = "Panel";
}
