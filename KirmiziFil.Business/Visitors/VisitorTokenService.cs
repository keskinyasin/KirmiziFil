using System.Security.Cryptography;
using KirmiziFil.Dto;
using Microsoft.AspNetCore.DataProtection;

namespace KirmiziFil.Business.Visitors;

/// <summary>Kayıt sonrası bildirim izni için: hangi etkinlik/atölye ve hangi e-posta.</summary>
public sealed record ActivityToken(RegistrationTarget Target, int ActivityId, string Email);

/// <summary>
/// Ziyaretçinin hesabı yok; kimliğini e-postasına gelen bağlantı ya da kodla kanıtlar.
/// Bu servis o bağlantılarda ve çerezlerde kullanılan imzalı, süreli değerleri üretir ve okur.
/// </summary>
public interface IVisitorTokenService
{
    /// <summary>"Kayıtlarım" bağlantısı ve çerezi için (60 gün).</summary>
    string CreateEmailToken(string email);

    string? ReadEmailToken(string? token);

    /// <summary>Kayıt sonrası "hatırlatma al" için (2 gün).</summary>
    string CreateActivityToken(RegistrationTarget target, int activityId, string email);

    ActivityToken? ReadActivityToken(string? token);
}

public class VisitorTokenService : IVisitorTokenService
{
    public static readonly TimeSpan EmailLifetime = TimeSpan.FromDays(60);
    private static readonly TimeSpan ActivityLifetime = TimeSpan.FromDays(2);

    private readonly ITimeLimitedDataProtector _email;
    private readonly ITimeLimitedDataProtector _activity;

    public VisitorTokenService(IDataProtectionProvider provider)
    {
        _email = provider.CreateProtector("KirmiziFil.Visitor.Email").ToTimeLimitedDataProtector();
        _activity = provider.CreateProtector("KirmiziFil.Visitor.Activity").ToTimeLimitedDataProtector();
    }

    public string CreateEmailToken(string email) => _email.Protect(Normalize(email), EmailLifetime);

    public string? ReadEmailToken(string? token)
    {
        var value = Unprotect(_email, token);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    public string CreateActivityToken(RegistrationTarget target, int activityId, string email) =>
        _activity.Protect($"{(int)target}|{activityId}|{Normalize(email)}", ActivityLifetime);

    public ActivityToken? ReadActivityToken(string? token)
    {
        var parts = Unprotect(_activity, token)?.Split('|', 3);

        if (parts is not { Length: 3 } || !int.TryParse(parts[0], out var target) || !int.TryParse(parts[1], out var id)
            || !Enum.IsDefined(typeof(RegistrationTarget), target) || parts[2].Length == 0)
        {
            return null;
        }

        return new ActivityToken((RegistrationTarget)target, id, parts[2]);
    }

    public static string Normalize(string email) => email.Trim().ToLowerInvariant();

    private static string? Unprotect(ITimeLimitedDataProtector protector, string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2000)
        {
            return null;
        }

        try
        {
            return protector.Unprotect(token);
        }
        catch (CryptographicException)
        {
            return null; // süresi dolmuş ya da değiştirilmiş
        }
    }
}
