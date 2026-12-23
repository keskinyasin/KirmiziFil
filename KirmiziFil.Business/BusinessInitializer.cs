using KirmiziFil.DataAccess;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KirmiziFil.Business;

public static class BusinessInitializer
{
    /// <summary>
    /// Uygulama açılırken çalışır: rolleri oluşturur; hiç kullanıcı yoksa ilk yöneticiyi
    /// "AdminSeed" ayarlarından (User Secrets) oluşturur. Şifre koda/depoya yazılmaz.
    /// </summary>
    public static async Task InitializeBusinessLayerAsync(this IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("KirmiziFil.Seed");
        var demoMode = bool.TryParse(configuration["Demo:Enabled"], out var demoEnabled) && demoEnabled;

        // Demo sunucusunda tablolar açılışta kurulur/güncellenir (Update-Database gerekmez); yerelde eskisi gibi elle yapılır
        if (demoMode)
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<int>(role));
            }
        }

        await RenameLegacyCategoriesAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), logger);

        // Demo site: ilk açılışta (demo hesabı yoksa) örnek içerikle doldur; gerçek yönetici oluşturulmaz
        if (demoMode)
        {
            await scope.ServiceProvider.GetRequiredService<KirmiziFil.Business.Demo.DemoSeeder>().EnsureAsync();
            return;
        }

        if (await userManager.Users.AnyAsync())
        {
            return;
        }

        var section = configuration.GetSection("AdminSeed");
        var email = section["Email"];
        var password = section["Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Admin paneli için hiç kullanıcı yok. İlk yöneticiyi oluşturmak için User Secrets'a " +
                "AdminSeed:Email ve AdminSeed:Password ekleyip uygulamayı yeniden başlat.");
            return;
        }

        var admin = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = string.IsNullOrWhiteSpace(section["DisplayName"]) ? "Yönetici" : section["DisplayName"]!,
            CreatedAt = DateTime.Now
        };

        var result = await userManager.CreateAsync(admin, password);

        if (!result.Succeeded)
        {
            logger.LogError("İlk yönetici oluşturulamadı: {Errors}",
                string.Join(" ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        logger.LogInformation("İlk yönetici oluşturuldu: {Email}", email);
    }
    /// <summary>
    /// Eski İngilizce adları Türkçeye çevirir (her açılışta çalışır, değişecek kayıt yoksa bir şey yapmaz):
    /// etkinlik ve blog kategorileri "Repair" → "Tamir", "Kafe" → "Vegan Food", "Workshop" → "Atölye";
    /// panelde değiştirilmemiş kart başlıkları da aynı şekilde.
    /// </summary>
    private static async Task RenameLegacyCategoriesAsync(AppDbContext db, ILogger logger)
    {
        var renames = new (string From, string To)[] { ("Repair", "Tamir"), ("Repair Cafe", "Tamir"), ("Kafe", "Vegan Food"), ("Workshop", "Atölye") };

        try
        {
            var count = 0;

            foreach (var (from, to) in renames)
            {
                count += await db.Events.Where(e => e.Category == from).ExecuteUpdateAsync(u => u.SetProperty(e => e.Category, to));
                count += await db.BlogPosts.Where(b => b.Category == from).ExecuteUpdateAsync(u => u.SetProperty(b => b.Category, to));
                count += await db.SiteContents.Where(c => c.Value == from && !c.Key.EndsWith(":en")).ExecuteUpdateAsync(u => u.SetProperty(c => c.Value, to));
            }

            if (count > 0)
            {
                logger.LogInformation("{Count} kayıtta eski ad (Repair/Kafe/Workshop) Türkçeye çevrildi.", count);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Eski kategori adları çevrilemedi.");
        }
    }

}
