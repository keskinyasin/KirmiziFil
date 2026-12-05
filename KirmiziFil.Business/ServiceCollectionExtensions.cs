using KirmiziFil.Business.Services;
using KirmiziFil.DataAccess;
using KirmiziFil.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KirmiziFil.Business;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Business ve DataAccess katmanlarını kaydeder. Web katmanı yalnızca bu metodu çağırır;
    /// DbContext'i ve repository'leri doğrudan bilmez.
    /// </summary>
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services, string connectionString)
    {
        services.AddMemoryCache();

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IBlogPostRepository, BlogPostRepository>();
        services.AddScoped<IRepairRequestRepository, RepairRequestRepository>();
        services.AddScoped<IWorkshopRepository, WorkshopRepository>();
        services.AddScoped<INewsletterRepository, NewsletterRepository>();
        services.AddScoped<ISiteContentRepository, SiteContentRepository>();

        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBlogService, BlogService>();
        services.AddScoped<IRepairService, RepairService>();
        services.AddScoped<IWorkshopService, WorkshopService>();
        services.AddScoped<INewsletterService, NewsletterService>();
        services.AddScoped<ISiteContentService, SiteContentService>();

        return services;
    }
}
