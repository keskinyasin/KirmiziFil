using KirmiziFil.Dto;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Content;

/// <summary>
/// Blog, atölye ve etkinliklerde ortak onay kuralları:
/// yönetici her içeriği düzenler ve yayınlar; editör yalnızca kendi oluşturduğu,
/// yayında olmayan içeriği düzenler ve onaya gönderir.
/// </summary>
public static class ReviewWorkflow
{
    public static bool CanEdit(IReviewable item, ContentActorDto actor)
    {
        return actor.IsAdmin || (!item.IsPublished && item.CreatedByUserId == actor.UserId);
    }

    /// <summary>Yayındaysa Published; değilse onay durumuna göre.</summary>
    public static ContentState StateOf(IReviewable item)
    {
        if (item.IsPublished)
        {
            return ContentState.Published;
        }

        return item.ReviewStatus switch
        {
            ContentReviewStatus.PendingReview => ContentState.PendingReview,
            ContentReviewStatus.ChangesRequested => ContentState.ChangesRequested,
            _ => ContentState.Draft
        };
    }

    /// <summary>Düğmeye göre yayın/onay durumunu ayarlar; hata varsa mesajını döner.</summary>
    public static string? Apply(IReviewable item, ContentSaveAction action, string? reviewNote, ContentActorDto actor)
    {
        switch (action)
        {
            case ContentSaveAction.SaveDraft:
                // Düzeltme istenmiş içeriği editör kaydederken not görünür kalsın.
                if (!(item.ReviewStatus == ContentReviewStatus.ChangesRequested && !actor.IsAdmin && !item.IsPublished))
                {
                    item.ReviewStatus = ContentReviewStatus.Draft;
                }

                item.IsPublished = false;
                return null;

            case ContentSaveAction.SubmitForReview:
                if (item.IsPublished)
                {
                    return "Yayındaki bir içerik onaya gönderilemez.";
                }

                item.ReviewStatus = ContentReviewStatus.PendingReview;
                item.ReviewNote = null;
                item.SubmittedAt = DateTime.Now;
                return null;

            case ContentSaveAction.Publish:
                if (!actor.IsAdmin)
                {
                    return "Yalnızca yöneticiler yayınlayabilir; onaya gönder.";
                }

                item.IsPublished = true;
                item.ReviewStatus = ContentReviewStatus.Draft;
                item.ReviewNote = null;
                return null;

            case ContentSaveAction.RequestChanges:
                if (!actor.IsAdmin)
                {
                    return "Bu işlemi yalnızca yöneticiler yapabilir.";
                }

                if (string.IsNullOrWhiteSpace(reviewNote))
                {
                    return "Düzeltme isterken editöre ne yapması gerektiğini bir notla yaz.";
                }

                if (reviewNote.Length > 1000)
                {
                    return "Not en fazla 1000 karakter olabilir.";
                }

                item.IsPublished = false;
                item.ReviewStatus = ContentReviewStatus.ChangesRequested;
                item.ReviewNote = reviewNote.Trim();
                return null;

            default:
                return "Geçersiz işlem.";
        }
    }

    /// <summary>
    /// Benzersiz adres üretir. Elle yazılmış adres doluysa hata döner; başlıktan üretildiyse sonuna sayı eklenir.
    /// </summary>
    public static async Task<(string? Slug, string? Error)> ResolveSlugAsync(
        string? requestedSlug, string title, Func<string, Task<bool>> exists)
    {
        var slug = SlugGenerator.From(string.IsNullOrWhiteSpace(requestedSlug) ? title : requestedSlug);

        if (slug.Length == 0)
        {
            return (null, "Başlıktan bir adres üretilemedi; adres alanını elle doldur.");
        }

        if (!await exists(slug))
        {
            return (slug, null);
        }

        if (!string.IsNullOrWhiteSpace(requestedSlug))
        {
            return (null, $"\"{slug}\" adresi başka bir kayıtta kullanılıyor.");
        }

        var baseSlug = slug.Length > SlugGenerator.MaxLength - 4 ? slug[..(SlugGenerator.MaxLength - 4)] : slug;
        var n = 2;
        string candidate;

        do
        {
            candidate = $"{baseSlug}-{n++}";
        }
        while (await exists(candidate));

        return (candidate, null);
    }
}
