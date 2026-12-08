using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Notifications;

/// <summary>
/// Onay akışı bildirimleri: editör onaya gönderince yöneticilere,
/// yönetici onaylayınca ya da düzeltme isteyince editöre. Hata olursa sessizce geçer; kaydı engellemez.
/// </summary>
public interface IReviewNotifier
{
    /// <summary>Blog/atölye/etkinlik kaydedildikten sonra çağrılır.</summary>
    Task AfterContentSaveAsync(ShareTarget target, int id, string title, int? createdByUserId,
        ContentSaveAction action, string? reviewNote, ContentActorDto actor, bool wasPending, bool isCourse = false);

    Task ShareSubmittedAsync(ShareTarget target, int id, string title, int editorUserId, bool isCourse = false);

    Task ShareDecidedAsync(ShareTarget target, int id, string title, int? editorUserId, int actorUserId, bool approved, string? note,
        bool isCourse = false);
}
