using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Admin.Models;
using Sanayi.Admin.Services;

namespace Sanayi.Admin.Controllers;

public class HomeController : AdminController
{
    public HomeController(ApiClient api) : base(api)
    {
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var dash = await Api.GetDashboardAsync(ct);
        if (await SessionGuardAsync(dash) is { } redirect)
        {
            return redirect;
        }

        var vm = new DashboardViewModel();
        if (dash.Ok && dash.Data != null)
        {
            vm.Data = dash.Data;
        }
        else
        {
            vm.LoadError = ErrorMessages.For(dash);
        }

        // The reports counter is a nice-to-have: ask for one row just to read the total.
        var reports = await Api.GetReportsAsync(1, 1, ct);
        if (reports.Ok && reports.Data != null)
        {
            vm.ReportsTotal = reports.Data.Total;
        }

        return View(vm);
    }

    [AllowAnonymous]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
