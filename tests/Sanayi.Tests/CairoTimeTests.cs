using Sanayi.Infrastructure.Services;
using Xunit;

namespace Sanayi.Tests;

/// <summary>
/// Egypt is UTC+2, and UTC+3 from the last Friday of April to the end of the last Thursday of October (since 2023).
/// The app uses the same rule, so a time in a notification text matches the one on the screen.
/// </summary>
public class CairoTimeTests
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0) =>
        new(y, m, d, h, min, 0, DateTimeKind.Utc);

    [Fact]
    public void Winter_is_utc_plus_2()
    {
        Assert.Equal(new DateTime(2026, 1, 15, 14, 0, 0), CairoTime.ToLocal(Utc(2026, 1, 15, 12)).WithoutKind());
        Assert.Equal(new DateTime(2026, 11, 7, 14, 0, 0), CairoTime.ToLocal(Utc(2026, 11, 7, 12)).WithoutKind());
    }

    [Fact]
    public void Summer_is_utc_plus_3()
    {
        Assert.Equal(new DateTime(2026, 7, 1, 15, 0, 0), CairoTime.ToLocal(Utc(2026, 7, 1, 12)).WithoutKind());
    }

    [Fact]
    public void Summer_time_starts_at_midnight_of_the_last_friday_of_april()
    {
        // 2026: the last Friday of April is the 24th, so it starts at 22:00 UTC on the 23rd.
        Assert.False(CairoTime.IsSummerTime(Utc(2026, 4, 23, 21, 59)));
        Assert.True(CairoTime.IsSummerTime(Utc(2026, 4, 23, 22, 0)));
        Assert.Equal(new DateTime(2026, 4, 23, 23, 59, 0), CairoTime.ToLocal(Utc(2026, 4, 23, 21, 59)).WithoutKind());
        Assert.Equal(new DateTime(2026, 4, 24, 1, 0, 0), CairoTime.ToLocal(Utc(2026, 4, 23, 22, 0)).WithoutKind());
    }

    [Fact]
    public void Summer_time_ends_at_the_end_of_the_last_thursday_of_october()
    {
        // 2026: the last Thursday of October is the 29th, so it ends at 21:00 UTC (24:00 Cairo summer time).
        Assert.True(CairoTime.IsSummerTime(Utc(2026, 10, 29, 20, 59)));
        Assert.False(CairoTime.IsSummerTime(Utc(2026, 10, 29, 21, 0)));
    }

    [Fact]
    public void There_was_no_summer_time_before_2023()
    {
        Assert.False(CairoTime.IsSummerTime(Utc(2022, 7, 1, 12)));
        Assert.Equal(new DateTime(2022, 7, 1, 14, 0, 0), CairoTime.ToLocal(Utc(2022, 7, 1, 12)).WithoutKind());
    }

    [Fact]
    public void The_text_matches_the_design_example()
    {
        // The notification of the design: "Thursday 22 October · 10:00 AM".
        Assert.Equal("الخميس 22 أكتوبر · 10:00 ص", CairoTime.Format(Utc(2026, 10, 22, 7)));
    }

    [Fact]
    public void Afternoon_hours_use_pm_and_midnight_is_twelve()
    {
        Assert.Equal("الجمعة 6 نوفمبر · 6:20 م", CairoTime.Format(Utc(2026, 11, 6, 16, 20)));
        Assert.Equal("السبت 7 نوفمبر · 12:05 ص", CairoTime.Format(Utc(2026, 11, 6, 22, 5)));
    }

    [Fact]
    public void Local_time_converts_back_to_the_same_instant()
    {
        foreach (var instant in new[] { Utc(2026, 1, 15, 12), Utc(2026, 7, 1, 12), Utc(2026, 4, 24, 12), Utc(2026, 11, 7, 8) })
        {
            Assert.Equal(instant, CairoTime.FromLocal(CairoTime.ToLocal(instant)));
        }
    }
}

internal static class DateTimeTestExtensions
{
    /// <summary>Compares only the clock fields: the kind of a converted time is not what these tests are about.</summary>
    public static DateTime WithoutKind(this DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
}
