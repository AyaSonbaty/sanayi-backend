using System.Globalization;

namespace Sanayi.Admin.Models;

/// <summary>A status chip: colour class + icon + Arabic label (never colour alone, as in the app design).</summary>
public sealed record Chip(string Css, string Icon, string Label);

/// <summary>Labels, chips and formatting used by the views (Arabic UI, Western digits).</summary>
public static class Ui
{
    private static readonly TimeZoneInfo? CairoTz = FindCairo();

    private static TimeZoneInfo? FindCairo()
    {
        foreach (var id in new[] { "Egypt Standard Time", "Africa/Cairo" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }
        return null;
    }

    public static DateTime ToCairo(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local
            ? value.ToUniversalTime()
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return CairoTz != null ? TimeZoneInfo.ConvertTimeFromUtc(utc, CairoTz) : utc.AddHours(2);
    }

    public static string Date(DateTime? value) =>
        value is null ? "—" : ToCairo(value.Value).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Size(long bytes)
    {
        if (bytes < 1024) return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#", CultureInfo.InvariantCulture) + " KB";
        return (bytes / 1024.0 / 1024.0).ToString("0.#", CultureInfo.InvariantCulture) + " MB";
    }

    public static string Names(IEnumerable<LocalizedNameDto>? list)
    {
        if (list == null) return "—";
        var names = list
            .Select(n => string.IsNullOrWhiteSpace(n.Ar) ? n.En : n.Ar)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToList();
        return names.Count == 0 ? "—" : string.Join("، ", names);
    }

    // ---------- worker verification ----------

    public static Chip VerifChip(string? s) => s switch
    {
        "UnderReview" => new Chip("chip-pending", "clock-history", "قيد المراجعة"),
        "NeedsCorrection" => new Chip("chip-correction", "pencil-square", "يلزم تعديل"),
        "Approved" => new Chip("chip-completed", "patch-check", "تم التوثيق"),
        "Rejected" => new Chip("chip-rejected", "x-circle", "مرفوض"),
        "Draft" => new Chip("chip-cancelled", "file-earmark", "مسودة"),
        _ => new Chip("chip-cancelled", "info-circle", s ?? "—")
    };

    // ---------- documents ----------

    public static string DocTypeLabel(string? t) => t switch
    {
        "IdFront" => "البطاقة · الوجه",
        "IdBack" => "البطاقة · الظهر",
        "Proof" => "إثبات خبرة",
        _ => t ?? "وثيقة"
    };

    public static Chip DocChip(string? s) => s switch
    {
        "Accepted" => new Chip("chip-completed", "check-circle", "مقبولة"),
        "NeedsResubmit" => new Chip("chip-correction", "arrow-repeat", "مطلوب تعديلها"),
        _ => new Chip("chip-pending", "clock-history", "قيد المراجعة")
    };

    // ---------- users and bookings ----------

    public static string RoleLabel(string? r) => r switch
    {
        "Customer" => "عميل",
        "Worker" => "صنايعي",
        "Admin" => "إدارة",
        _ => r ?? "—"
    };

    public static Chip BookingChip(string? s) => s switch
    {
        "Pending" => new Chip("chip-pending", "clock-history", "قيد الانتظار"),
        "Accepted" => new Chip("chip-accepted", "check-circle", "مقبول"),
        "InProgress" => new Chip("chip-progress", "tools", "جاري التنفيذ"),
        "Completed" => new Chip("chip-completed", "check2-circle", "مكتمل"),
        "Rejected" => new Chip("chip-rejected", "x-circle", "مرفوض"),
        "Cancelled" => new Chip("chip-cancelled", "slash-circle", "ملغي"),
        _ => new Chip("chip-cancelled", "info-circle", s ?? "—")
    };

    public static Chip AccountChip(AdminReportPartyDto? p)
    {
        if (p == null) return new Chip("chip-cancelled", "info-circle", "—");
        if (p.IsDeleted) return new Chip("chip-cancelled", "slash-circle", "حساب محذوف");
        if (!p.IsActive) return new Chip("chip-rejected", "person-x", "موقوف");
        return new Chip("chip-completed", "person-check", "نشط");
    }

    public static string CategoryName(AdminReportDto r) =>
        !string.IsNullOrWhiteSpace(r.CategoryNameAr) ? r.CategoryNameAr! : (r.CategoryNameEn ?? "—");

    // ---------- category icons (Material names used by the API -> Bootstrap Icons) ----------

    private static readonly Dictionary<string, (string Bi, string Label)> CategoryIcons = new()
    {
        ["plumbing"] = ("droplet-half", "سباكة"),
        ["bolt"] = ("lightning-charge-fill", "كهرباء"),
        ["carpenter"] = ("hammer", "نجارة"),
        ["format_paint"] = ("paint-bucket", "نقاشة"),
        ["ac_unit"] = ("snow", "تكييف"),
        ["home_repair_service"] = ("tools", "صيانة أجهزة"),
        ["cleaning_services"] = ("stars", "تنظيف"),
        ["more_horiz"] = ("three-dots", "أخرى"),
        ["build"] = ("wrench-adjustable", "مفتاح ربط"),
        ["handyman"] = ("tools", "أدوات"),
        ["construction"] = ("cone-striped", "إنشاءات"),
        ["pest_control"] = ("bug", "مكافحة حشرات"),
        ["roofing"] = ("house-door", "أسقف"),
        ["window"] = ("window", "نوافذ"),
        ["local_shipping"] = ("truck", "نقل"),
        ["yard"] = ("flower1", "حدائق")
    };

    public static string IconBi(string? materialName) =>
        materialName != null && CategoryIcons.TryGetValue(materialName, out var v) ? v.Bi : "tag";

    public static string IconLabel(string? materialName) =>
        materialName != null && CategoryIcons.TryGetValue(materialName, out var v) ? v.Label : (materialName ?? "—");

    public static bool IsImage(string? contentType) =>
        contentType != null && contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);

    public static bool IsPdf(string? contentType) =>
        string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase);
}
