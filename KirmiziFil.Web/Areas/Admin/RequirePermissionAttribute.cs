using KirmiziFil.Business.Identity;
using KirmiziFil.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KirmiziFil.Web.Areas.Admin;

/// <summary>
/// Editörün bu bölüme izni yoksa "yetkisiz" sayfasına yönlendirir.
/// Birden çok izin verilirse en az biri yeterlidir. Yöneticiler her zaman geçer.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequirePermissionAttribute : Attribute, IAuthorizationFilter
{
    public RequirePermissionAttribute(EditorPermissions permissions)
    {
        Permissions = permissions;
    }

    public EditorPermissions Permissions { get; }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;

        // Giriş yapılmamışsa [Authorize] giriş sayfasına yönlendirir.
        if (user.Identity?.IsAuthenticated != true)
        {
            return;
        }

        if (!user.CanAny(Permissions))
        {
            context.Result = new ForbidResult();
        }
    }
}
