using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess;

public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<int>, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();

    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();

    public DbSet<RepairRequest> RepairRequests => Set<RepairRequest>();

    public DbSet<Workshop> Workshops => Set<Workshop>();

    public DbSet<WorkshopSession> WorkshopSessions => Set<WorkshopSession>();

    public DbSet<SessionAttendance> SessionAttendances => Set<SessionAttendance>();

    public DbSet<WorkshopRegistration> WorkshopRegistrations => Set<WorkshopRegistration>();

    public DbSet<EventRegistration> EventRegistrations => Set<EventRegistration>();

    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();

    public DbSet<SiteContent> SiteContents => Set<SiteContent>();

    public DbSet<PageView> PageViews => Set<PageView>();

    public DbSet<ClickEvent> ClickEvents => Set<ClickEvent>();

    public DbSet<Suggestion> Suggestions => Set<Suggestion>();

    public DbSet<ShareDraft> ShareDrafts => Set<ShareDraft>();

    public DbSet<PushDevice> PushDevices => Set<PushDevice>();

    public DbSet<VisitorDevice> VisitorDevices => Set<VisitorDevice>();

    public DbSet<VisitorDeviceLink> VisitorDeviceLinks => Set<VisitorDeviceLink>();

    public DbSet<ReminderLog> ReminderLogs => Set<ReminderLog>();

    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<Meeting> Meetings => Set<Meeting>();

    // Topluluk (gönüllü ve destekçi üye başvuruları)
    public DbSet<CommunityApplication> CommunityApplications => Set<CommunityApplication>();

    public DbSet<OrganizerAccess> OrganizerAccesses => Set<OrganizerAccess>();
    public DbSet<SiteImage> SiteImages => Set<SiteImage>();
    public DbSet<BlogSubmission> BlogSubmissions => Set<BlogSubmission>();
    public DbSet<OrganizerMessage> OrganizerMessages => Set<OrganizerMessage>();

    // İkinci el
    public DbSet<SecondHandItem> SecondHandItems => Set<SecondHandItem>();
    public DbSet<SecondHandDonation> SecondHandDonations => Set<SecondHandDonation>();

    // Kasa (gelir-gider)
    public DbSet<CashEntry> CashEntries => Set<CashEntry>();
    public DbSet<CashCategory> CashCategories => Set<CashCategory>();
    public DbSet<CashPeriod> CashPeriods => Set<CashPeriod>();
    public DbSet<CashPeriodShare> CashPeriodShares => Set<CashPeriodShare>();
    public DbSet<CashShareholder> CashShareholders => Set<CashShareholder>();
    public DbSet<CashSettings> CashSettingsRows => Set<CashSettings>();
    public DbSet<CashLog> CashLogs => Set<CashLog>();

    public DbSet<MeetingParticipant> MeetingParticipants => Set<MeetingParticipant>();

    public DbSet<MeetingDecision> MeetingDecisions => Set<MeetingDecision>();

    public DbSet<MeetingTemplate> MeetingTemplates => Set<MeetingTemplate>();

    public DbSet<SearchLog> SearchLogs => Set<SearchLog>();

    public DbSet<AppNotification> AppNotifications => Set<AppNotification>();

    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CreatedAt == default)
            {
                entry.Entity.CreatedAt = DateTime.Now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
