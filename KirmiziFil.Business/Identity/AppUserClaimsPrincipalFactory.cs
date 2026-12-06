using System.Security.Claims;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace KirmiziFil.Business.Identity;

/// <summary>
/// Giriş çerezine kullanıcının görünen adını ve editör izinlerini ekler.
/// Güvenlik damgası doğrulaması (1 dk) çerezi yenilerken izinler de güncellenir.
/// </summary>
public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<AppUser, IdentityRole<int>>
{
    public AppUserClaimsPrincipalFactory(
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole<int>> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AppClaimTypes.DisplayName, user.DisplayName));
        identity.AddClaim(new Claim(AppClaimTypes.Permissions, ((int)user.Permissions).ToString()));
        return identity;
    }
}
