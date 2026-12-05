using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Dto;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Business.Services;

public class NewsletterService : INewsletterService
{
    private readonly INewsletterRepository _newsletterRepository;

    public NewsletterService(INewsletterRepository newsletterRepository)
    {
        _newsletterRepository = newsletterRepository;
    }

    public async Task<NewsletterResult> SubscribeAsync(string email, string source)
    {
        var normalized = email.Trim().ToLowerInvariant();

        if (await _newsletterRepository.ExistsAsync(normalized))
        {
            return NewsletterResult.AlreadySubscribed;
        }

        try
        {
            await _newsletterRepository.AddAsync(new NewsletterSubscriber
            {
                Email = normalized,
                Source = source,
                ConsentGivenAt = DateTime.Now
            });

            return NewsletterResult.Subscribed;
        }
        catch (DbUpdateException)
        {
            // Aynı anda gelen çift kayıt benzersiz indekse takıldı
            return NewsletterResult.AlreadySubscribed;
        }
    }
}
