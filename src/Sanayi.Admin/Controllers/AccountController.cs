using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Admin.Models;
using Sanayi.Admin.Services;

namespace Sanayi.Admin.Controllers;

public class AccountController : Controller
{
    private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;

    private readonly ApiClient _api;

    public AccountController(ApiClient api)
    {
        _api = api;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl,
            Error = TempData["err"] as string
        });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(string? email, string? password, string? returnUrl, CancellationToken ct)
    {
        email = email?.Trim();

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            return View(new LoginViewModel
            {
                Email = email,
                ReturnUrl = returnUrl,
                Error = "أدخل البريد الإلكتروني وكلمة المرور."
            });
        }

        var result = await _api.LoginAsync(email, password, ct);
        if (!result.Ok || result.Data == null || string.IsNullOrEmpty(result.Data.AccessToken))
        {
            var message = result.Status is 400 or 401
                ? ErrorMessages.For(new ApiResult { Status = 0, Code = "invalid_credentials" })
                : ErrorMessages.Full(result);

            return View(new LoginViewModel { Email = email, ReturnUrl = returnUrl, Error = message });
        }

        var user = result.Data.User;
        if (!string.IsNullOrEmpty(user?.Role) && !string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            return View(new LoginViewModel
            {
                Email = email,
                ReturnUrl = returnUrl,
                Error = "هذا الحساب ليس حساب إدارة."
            });
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user?.Id.ToString() ?? string.Empty),
            new(ClaimTypes.Name, string.IsNullOrWhiteSpace(user?.FullName) ? email : user!.FullName!),
            new(ClaimTypes.Email, user?.Email ?? email),
            new(ClaimTypes.Role, "Admin")
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
        var props = new AuthenticationProperties { IsPersistent = false };
        AuthTokens.Store(props, result.Data);

        await HttpContext.SignInAsync(Scheme, principal, props);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        // Revoke the refresh token on the server first (best effort), then drop our cookie.
        var refreshToken = await HttpContext.GetTokenAsync(Scheme, "refresh_token");
        if (!string.IsNullOrEmpty(refreshToken))
        {
            await _api.LogoutAsync(refreshToken, ct);
        }

        await HttpContext.SignOutAsync(Scheme);
        return RedirectToAction(nameof(Login));
    }
}
