using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class NewsletterRepository : INewsletterRepository
{
    private readonly AppDbContext _context;

    public NewsletterRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<bool> ExistsAsync(string email)
    {
        return _context.NewsletterSubscribers.AnyAsync(s => s.Email == email);
    }

    public async Task AddAsync(NewsletterSubscriber subscriber)
    {
        _context.NewsletterSubscribers.Add(subscriber);
        await _context.SaveChangesAsync();
    }
}
