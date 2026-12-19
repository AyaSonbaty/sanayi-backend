using Microsoft.AspNetCore.Mvc;
using Sanayi.Admin.Models;
using Sanayi.Admin.Services;

namespace Sanayi.Admin.Controllers;

public class CategoriesController : AdminController
{
    public CategoriesController(ApiClient api) : base(api)
    {
    }

    [HttpGet]
    public Task<IActionResult> Index(CancellationToken ct) => BuildIndexAsync(new CategoryForm(), null, ct);

    [HttpPost]
    public async Task<IActionResult> Create(CategoryForm form, CancellationToken ct)
    {
        var res = await Api.CreateCategoryAsync(ToBody(form), ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash("تمت إضافة التصنيف.");
            return RedirectToAction(nameof(Index));
        }

        // Stay on the page and keep what the admin typed.
        return await BuildIndexAsync(form, ErrorMessages.Full(res), ct);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, CategoryForm form, CancellationToken ct)
    {
        var res = await Api.UpdateCategoryAsync(id, ToBody(form), ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash("تم حفظ التعديلات.");
        }
        else
        {
            FlashError(res);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(Guid id, bool isActive, CancellationToken ct)
    {
        var res = await Api.SetCategoryActiveAsync(id, isActive, ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        if (res.Ok)
        {
            Flash(isActive ? "تم تفعيل التصنيف." : "تم تعطيل التصنيف. الحجوزات الحالية لا تتأثر.");
        }
        else
        {
            FlashError(res);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> BuildIndexAsync(CategoryForm form, string? formError, CancellationToken ct)
    {
        var res = await Api.GetCategoriesAsync(ct);
        if (await SessionGuardAsync(res) is { } redirect)
        {
            return redirect;
        }

        var vm = new CategoriesViewModel { NewForm = form };
        if (res.Ok && res.Data != null)
        {
            vm.Items = res.Data.OrderBy(c => c.SortOrder).ToList();
        }
        else
        {
            vm.LoadError = ErrorMessages.For(res);
        }

        ViewData["FormError"] = formError;
        return View("Index", vm);
    }

    private static SaveCategoryBody ToBody(CategoryForm form) =>
        new(form.NameAr?.Trim(), form.NameEn?.Trim(), form.IconName);
}
