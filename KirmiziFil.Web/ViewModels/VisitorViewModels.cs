using KirmiziFil.Dto;

namespace KirmiziFil.Web.ViewModels;

public class VisitorPageViewModel
{
    /// <summary>Doğrulanmışsa kayıtlar; yoksa giriş formu gösterilir.</summary>
    public VisitorRegistrationsDto? Registrations { get; set; }

    public string? Flash { get; set; }

    /// <summary>Kod istendiyse: kod adımında gösterilecek e-posta.</summary>
    public string? CodeEmail { get; set; }
}

/// <summary>Tarayıcının bildirim aboneliği ve (kayıt sonrasıysa) kayıt belirteci.</summary>
public class VisitorSubscribeModel
{
    public string Endpoint { get; set; } = "";
    public string P256dh { get; set; } = "";
    public string Auth { get; set; } = "";
    public string? UserAgent { get; set; }
    public string? Token { get; set; }
}

/// <summary>Kayıt sonrası "hatırlatmayı telefona al" kutusu için.</summary>
public static class VisitorKeys
{
    public const string ReminderToken = "ReminderToken";
}
