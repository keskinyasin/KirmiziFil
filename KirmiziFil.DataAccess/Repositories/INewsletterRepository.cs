using KirmiziFil.Entities;

namespace KirmiziFil.DataAccess.Repositories;

public interface INewsletterRepository
{
    Task<bool> ExistsAsync(string email);

    Task AddAsync(NewsletterSubscriber subscriber);
}
