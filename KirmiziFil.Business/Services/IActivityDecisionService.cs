using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>Asgari katılımcı kuralında karar bekleyenler (panel uyarısı ve yönetici e-postası için).</summary>
public interface IActivityDecisionService
{
    Task<IReadOnlyList<ActivityDecisionDto>> GetDueAsync();

    /// <summary>Yöneticilere henüz bildirilmemiş kararlar için e-posta gönderir ve işaretler.</summary>
    Task<int> NotifyAdminsAsync();
}
