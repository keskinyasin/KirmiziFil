using KirmiziFil.Business.Identity;
using KirmiziFil.Business.Notifications;
using KirmiziFil.Business.Services;
using KirmiziFil.Business.Visitors;
using KirmiziFil.DataAccess;
using KirmiziFil.DataAccess.Repositories;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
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

        // Admin paneli kullanıcıları (Yönetici / Editör)
        services
            .AddIdentity<AppUser, IdentityRole<int>>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<TurkishIdentityErrorDescriber>()
            .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>();

        // Rol değişikliği / devre dışı bırakma açık oturumlara en geç 1 dakikada yansısın.
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.FromMinutes(1));

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IBlogPostRepository, BlogPostRepository>();
        services.AddScoped<IRepairRequestRepository, RepairRequestRepository>();
        services.AddScoped<IWorkshopRepository, WorkshopRepository>();
        services.AddScoped<INewsletterRepository, NewsletterRepository>();
        services.AddScoped<ISiteContentRepository, SiteContentRepository>();
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<ISuggestionRepository, SuggestionRepository>();
        services.AddScoped<IShareDraftRepository, ShareDraftRepository>();
        services.AddScoped<IPushDeviceRepository, PushDeviceRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IVisitorRepository, VisitorRepository>();
        services.AddScoped<ICalendarRepository, CalendarRepository>();
        services.AddScoped<IStatsRepository, StatsRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<ICashRepository, CashRepository>();
        services.AddScoped<ISecondHandRepository, SecondHandRepository>();
        services.AddScoped<ICommunityRepository, CommunityRepository>();
        services.AddScoped<IOrganizerAccessRepository, OrganizerAccessRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<ISiteImageRepository, SiteImageRepository>();
        services.AddScoped<IBlogSubmissionRepository, BlogSubmissionRepository>();
        services.AddScoped<IMeetingRepository, MeetingRepository>();
        services.AddScoped<ISearchRepository, SearchRepository>();

        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBlogService, BlogService>();
        services.AddScoped<IRepairService, RepairService>();
        services.AddScoped<IWorkshopService, WorkshopService>();
        services.AddScoped<INewsletterService, NewsletterService>();
        services.AddScoped<ISiteContentService, SiteContentService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<ISuggestionService, SuggestionService>();
        services.AddScoped<IBlogAdminService, BlogAdminService>();
        services.AddScoped<IWorkshopAdminService, WorkshopAdminService>();
        services.AddScoped<IEventAdminService, EventAdminService>();
        services.AddScoped<IRegistrationAdminService, RegistrationAdminService>();
        services.AddScoped<IActivityDecisionService, ActivityDecisionService>();
        services.AddScoped<IShareKitService, ShareKitService>();
        services.AddScoped<IReviewQueueService, ReviewQueueService>();
        services.AddScoped<ICourseAttendanceService, CourseAttendanceService>();
        services.AddScoped<IRepairAdminService, RepairAdminService>();
        services.AddScoped<ICalendarService, CalendarService>();
        services.AddScoped<IStatsService, StatsService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<ISecondHandService, SecondHandService>();
        services.AddScoped<ICommunityService, CommunityService>();
        services.AddScoped<IOrganizerAccessService, OrganizerAccessService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ISiteImageService, SiteImageService>();
        services.AddScoped<IBlogSubmissionService, BlogSubmissionService>();
        services.AddScoped<KirmiziFil.Business.Demo.DemoSeeder>();
        services.AddScoped<IBlogSubmissionPublishNotifier, BlogSubmissionPublishNotifier>();
        services.AddScoped<IPaymentExpiryService, PaymentExpiryService>();
        services.AddScoped<KirmiziFil.Business.Cash.ICashService, KirmiziFil.Business.Cash.CashService>();
        services.AddScoped<KirmiziFil.Business.Cash.ICashExcelService, KirmiziFil.Business.Cash.CashExcelService>();
        services.AddScoped<IMeetingService, MeetingService>();
        services.AddScoped<ISearchService, SearchService>();

        // Bildirimler (ayarlar: appsettings.json → "Email")
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<INotificationService, NotificationService>();

        // Telefon/bilgisayar bildirimleri (ayarlar: appsettings.json → "Push")
        services.AddSingleton<VapidKeyProvider>();
        services.AddSingleton(_ => new Lib.Net.Http.WebPush.PushServiceClient(new HttpClient { Timeout = TimeSpan.FromSeconds(15) }));
        services.AddScoped<WebPushSender>();
        services.AddScoped<IPushNotificationService, PushNotificationService>();
        services.AddScoped<IReviewNotifier, ReviewNotifier>();
        services.AddScoped<INotificationCenter, NotificationCenter>();
        services.AddHostedService<DecisionReminderService>();
        services.AddHostedService<MeetingFollowUpService>();

        // Ziyaretçiler: "Kayıtlarım", hatırlatma bildirimleri ve e-postaları
        services.AddSingleton<IVisitorTokenService, VisitorTokenService>();
        services.AddScoped<IVisitorPushService, VisitorPushService>();
        services.AddScoped<IVisitorService, VisitorService>();
        services.AddScoped<IReminderService, ReminderService>();
        services.AddHostedService<ReminderWorker>();
        services.AddHostedService<PaymentExpiryWorker>();
        services.AddSingleton<Analytics.VisitorHasher>();

        return services;
    }
}
