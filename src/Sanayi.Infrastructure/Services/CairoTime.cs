using System.Globalization;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// Cairo wall-clock time for the texts the server writes (notification bodies).
/// Egypt is UTC+2, and UTC+3 in summer: from the last Friday of April until the end of the last
/// Thursday of October (since 2023). The rule is written out by hand instead of using
/// TimeZoneInfo so the result is the same on Windows and Linux, and the app uses the same rule.
/// </summary>
internal static class CairoTime
{
    private static readonly string[] MonthsAr =
    {
        "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
        "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
    };

    private static readonly string[] DaysAr =
    {
        "الأحد", "الإثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"
    };

    public static DateTime ToLocal(DateTime utc)
    {
        var value = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return value.AddHours(IsSummerTime(value) ? 3 : 2);
    }

    /// <summary>The UTC instant of a Cairo wall-clock time (used by the demo-data seeder).</summary>
    public static DateTime FromLocal(DateTime local)
    {
        var offset = IsSummerTime(DateTime.SpecifyKind(local.AddHours(-2), DateTimeKind.Utc)) ? 3 : 2;
        return DateTime.SpecifyKind(local.AddHours(-offset), DateTimeKind.Utc);
    }

    public static bool IsSummerTime(DateTime utc)
    {
        if (utc.Year < 2023) return false;

        // Starts 00:00 on the last Friday of April (still UTC+2), ends 24:00 on the last Thursday of October (UTC+3).
        var start = LastWeekday(utc.Year, 4, DayOfWeek.Friday).AddHours(-2);
        var end = LastWeekday(utc.Year, 10, DayOfWeek.Thursday).AddDays(1).AddHours(-3);
        return utc >= start && utc < end;
    }

    /// <summary>"الخميس 22 أكتوبر · 10:00 ص" in Cairo time, Western digits.</summary>
    public static string Format(DateTime utc)
    {
        var local = ToLocal(utc);
        var hour = local.Hour % 12;
        if (hour == 0) hour = 12;
        var suffix = local.Hour < 12 ? "ص" : "م";

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} {1} {2} · {3}:{4:00} {5}",
            DaysAr[(int)local.DayOfWeek],
            local.Day,
            MonthsAr[local.Month - 1],
            hour,
            local.Minute,
            suffix);
    }

    private static DateTime LastWeekday(int year, int month, DayOfWeek weekday)
    {
        var day = new DateTime(year, month, DateTime.DaysInMonth(year, month), 0, 0, 0, DateTimeKind.Utc);
        while (day.DayOfWeek != weekday) day = day.AddDays(-1);
        return day;
    }
}
