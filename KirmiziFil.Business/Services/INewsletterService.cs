using KirmiziFil.Dto;

namespace KirmiziFil.Business.Services;

public interface INewsletterService
{
    Task<NewsletterResult> SubscribeAsync(string email, string source);
}
