using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

/// <summary>Blog yazısı, atölye ve etkinlik için sosyal medya paylaşım paketi.</summary>
public interface IShareKitService
{
    /// <param name="baseUrl">Sitenin adresi, örn. https://kirmizifil.com</param>
    Task<ShareKitDto?> GetAsync(ShareTarget target, int id, string baseUrl);
}
