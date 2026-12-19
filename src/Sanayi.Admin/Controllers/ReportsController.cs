using Microsoft.AspNetCore.Mvc;
using Sanayi.Admin.Models;
using Sanayi.Admin.Services;

namespace Sanayi.Admin.Controllers;

public class ReportsController : AdminController
{
    public ReportsController(ApiClient api) : base(api)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(1, page);

        var res = await Api.GetReportsAsync(page, PageSize, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        var vm = new ReportsViewModel { PageNumber = page };
        if (res.Ok && res.Data != null)
        {
            vm.Page = res.Data;
            vm.TotalPages = TotalPages(res.Data.Total, PageSize);
        }
        else
        {
            vm.LoadError = ErrorMessages.For(res);
        }

        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Suspend(Guid userId, int page = 1, CancellationToken ct = default)
    {
        var res = await Api.SuspendUserAsync(userId, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash("تم إيقاف الحساب. لن يتمكن صاحبه من استخدام التطبيق حتى إعادة التفعيل.");
        }
        else if (res.Status == 403)
        {
            TempData["err"] = "لا يمكن إيقاف حساب إدارة.";
        }
        else
        {
            FlashError(res);
        }

        return RedirectToAction(nameof(Index), new { page });
    }

    [HttpPost]
    public async Task<IActionResult> Reactivate(Guid userId, int page = 1, CancellationToken ct = default)
    {
        var res = await Api.ReactivateUserAsync(userId, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash("تمت إعادة تفعيل الحساب.");
        }
        else
        {
            FlashError(res);
        }

        return RedirectToAction(nameof(Index), new { page });
    }
}
