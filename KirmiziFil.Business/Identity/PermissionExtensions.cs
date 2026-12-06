using System.Security.Claims;
using KirmiziFil.Entities;

namespace KirmiziFil.Business.Identity;

public static class PermissionExtensions
{
    /// <summary>Kullanıcının izinleri; yöneticide hepsi.</summary>
    public static EditorPermissions Permissions(this ClaimsPrincipal user)
    {
        if (user.IsInRole(AppRoles.Admin))
        {
            return EditorPermissionSets.All;
        }

        var value = user.FindFirst(AppClaimTypes.Permissions)?.Value;

        // İzin bilgisi olmayan eski oturumlar ilk yenilemeye kadar önceki davranışla devam eder.
        return int.TryParse(value, out var number) ? (EditorPermissions)number : EditorPermissionSets.Default;
    }

    /// <summary>Verilen izinlerin hepsine sahip mi?</summary>
    public static bool Can(this ClaimsPrincipal user, EditorPermissions permission)
    {
        return (user.Permissions() & permission) == permission;
    }

    /// <summary>Verilen izinlerden en az birine sahip mi?</summary>
    public static bool CanAny(this ClaimsPrincipal user, EditorPermissions permissions)
    {
        return (user.Permissions() & permissions) != 0;
    }
}
