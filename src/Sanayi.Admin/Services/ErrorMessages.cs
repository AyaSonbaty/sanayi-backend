namespace Sanayi.Admin.Services;

/// <summary>
/// The API sends stable machine codes only (never UI copy), so the dashboard owns the Arabic text.
/// </summary>
public static class ErrorMessages
{
    private static readonly Dictionary<string, string> Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["verification_invalid_state"] = "الملف ليس في حالة «قيد المراجعة»، لذلك لا يمكن اتخاذ قرار عليه الآن.",
        ["account_deleted"] = "هذا الحساب محذوف ولا يمكن تنفيذ الإجراء عليه.",
        ["too_many_requests"] = "محاولات كثيرة في وقت قصير. انتظر دقيقة ثم حاول مرة أخرى.",
        ["invalid_credentials"] = "البريد الإلكتروني أو كلمة المرور غير صحيحة.",
        ["not_found"] = "العنصر المطلوب غير موجود.",
        ["forbidden"] = "ليست لديك صلاحية لتنفيذ هذا الإجراء.",
        ["validation_failed"] = "بعض البيانات ناقصة أو غير صحيحة.",
        ["network"] = "تعذّر الاتصال بالـ API. تأكد أن الخادم يعمل وأن العنوان صحيح في appsettings.json.",
        ["timeout"] = "انتهت مهلة الاتصال بالـ API. حاول مرة أخرى."
    };

    private static readonly Dictionary<string, string> FieldCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["required"] = "هذا الحقل مطلوب",
        ["too_long"] = "النص أطول من المسموح",
        ["max_length"] = "النص أطول من المسموح",
        ["taken"] = "الاسم مستخدم بالفعل",
        ["invalid"] = "قيمة غير صالحة",
        ["unknown_icon"] = "أيقونة غير مسموحة"
    };

    private static readonly Dictionary<string, string> FieldLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["nameAr"] = "الاسم بالعربية",
        ["nameEn"] = "الاسم بالإنجليزية",
        ["iconName"] = "الأيقونة",
        ["note"] = "الملاحظة",
        ["reason"] = "السبب",
        ["email"] = "البريد الإلكتروني",
        ["password"] = "كلمة المرور",
        ["documents"] = "المستندات"
    };

    public static string For(ApiResult r)
    {
        if (!string.IsNullOrEmpty(r.Code) && Codes.TryGetValue(r.Code, out var known))
        {
            return known;
        }

        var generic = r.Status switch
        {
            400 => "بيانات غير صحيحة.",
            401 => "انتهت الجلسة. سجّل الدخول من جديد.",
            403 => "ليست لديك صلاحية لتنفيذ هذا الإجراء.",
            404 => "العنصر المطلوب غير موجود.",
            409 => "لا يمكن تنفيذ الإجراء في الحالة الحالية.",
            429 => "محاولات كثيرة في وقت قصير. انتظر دقيقة ثم حاول مرة أخرى.",
            >= 500 => "حدث خطأ في الخادم. حاول مرة أخرى بعد قليل.",
            _ => "تعذّر تنفيذ الطلب."
        };

        return string.IsNullOrEmpty(r.Code) ? generic : $"{generic} ({r.Code})";
    }

    /// <summary>Field-level errors first (name: message), otherwise the general message.</summary>
    public static string Full(ApiResult r)
    {
        if (r.FieldErrors.Count == 0)
        {
            return For(r);
        }

        var parts = new List<string>();
        foreach (var (field, codes) in r.FieldErrors)
        {
            var key = field.Length > 0 ? char.ToLowerInvariant(field[0]) + field[1..] : field;
            var label = FieldLabels.TryGetValue(key, out var l) ? l : key;
            foreach (var code in codes)
            {
                var text = FieldCodes.TryGetValue(code, out var m) ? m : $"قيمة غير صالحة ({code})";
                parts.Add($"{label}: {text}");
            }
        }

        return parts.Count == 0 ? For(r) : string.Join(" — ", parts);
    }
}
