using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using KirmiziFil.Web.Areas.Admin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KirmiziFil.Web.Areas.Admin.Controllers;

[Route("admin")]
public class AccountController : AdminControllerBase
{
    private readonly IAccountService _accountService;

    public AccountController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [AllowAnonymous]
    [HttpGet("giris")]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new LoginFormModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost("giris")]
    public async Task<IActionResult> Login(LoginFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = await _accountService.SignInAsync(form.Email, form.Password, form.RememberMe);

        switch (result)
        {
            case LoginResult.Success:
                return Url.IsLocalUrl(form.ReturnUrl)
                    ? LocalRedirect(form.ReturnUrl)
                    : RedirectToAction("Index", "Dashboard");

            case LoginResult.LockedOut:
                ModelState.AddModelError("", "Hesabın kilitli. Çok sayıda hatalı deneme yaptıysan 15 dakika sonra tekrar dene; devam ederse bir yöneticiye haber ver.");
                break;

            default:
                ModelState.AddModelError("", "E-posta ya da şifre hatalı.");
                break;
        }

        form.Password = "";
        return View(form);
    }

    [HttpPost("cikis")]
    public async Task<IActionResult> Logout()
    {
        await _accountService.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("yetkisiz")]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpGet("sifre")]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordFormModel());
    }

    [HttpPost("sifre")]
    public async Task<IActionResult> ChangePassword(ChangePasswordFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = await _accountService.ChangePasswordAsync(CurrentUserId, form.CurrentPassword, form.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error);
            }

            return View(new ChangePasswordFormModel());
        }

        Flash("Şifren değiştirildi.");
        return RedirectToAction("Index", "Dashboard");
    }
}
