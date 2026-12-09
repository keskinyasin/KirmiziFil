namespace KirmiziFil.Entities;

/// <summary>
/// Ziyaretçiye gönderilen hatırlatmalar: aynı hatırlatma iki kez gitmesin diye.
/// Bir kayıt için bir gün önce (Day) ve her buluşma/dersten bir saat önce (Hour).
/// </summary>
public class ReminderLog : BaseEntity
{
    public bool IsEvent { get; set; }

    public int RegistrationId { get; set; }

    /// <summary>Atölye/kurs oturumu; etkinliklerde 0.</summary>
    public int SessionId { get; set; }

    /// <summary>"Day" ya da "Hour".</summary>
    public string Kind { get; set; } = "";

    /// <summary>"Push", "Email" ya da "None" (ulaşılacak yol yoktu).</summary>
    public string Channel { get; set; } = "";
}

public static class ReminderKinds
{
    public const string Day = "Day";
    public const string Hour = "Hour";
}

public static class ReminderChannels
{
    public const string Push = "Push";
    public const string Email = "Email";
    public const string None = "None";
}
