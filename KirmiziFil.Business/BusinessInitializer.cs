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

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<int>(role));
            }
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
}
