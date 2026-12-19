using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Admin.Services;

namespace Sanayi.Admin.Controllers;

/// <summary>Base for every page behind the admin sign-in.</summary>
[Authorize]
public abstract class AdminController : Controller
{
    protected const int PageSize = 20;

    protected AdminController(ApiClient api)
    {
        Api = api;
    }

    protected ApiClient Api { get; }

    /// <summary>
    /// If the API says the session is gone (401 even after a refresh), sign out and go to the login page.
    /// Returns null when the session is fine.
    /// </summary>
    protected async Task<IActionResult?> SessionGuardAsync(ApiResult result)
    {
        if (!result.SessionExpired)
        {
            return null;
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["err"] = "انتهت الجلسة. سجّل الدخول من جديد.";
        return RedirectToAction("Login", "Account");
    }

    protected void Flash(string message) => TempData["ok"] = message;

    protected void FlashError(ApiResult result) => TempData["err"] = ErrorMessages.Full(result);

    protected static int TotalPages(int total, int pageSize) =>
        Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
}
