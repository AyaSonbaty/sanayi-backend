using Sanayi.Application.Reviews;
using Xunit;

namespace Sanayi.Tests;

public class ReviewRulesTests
{
    private static readonly DateTime Created = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(5, true)]
    [InlineData(0, false)]
    [InlineData(6, false)]
    [InlineData(-1, false)]
    public void Rating_must_be_between_1_and_5(int rating, bool valid)
    {
        Assert.Equal(valid, ReviewRules.IsValidRating(rating));
    }

    [Fact]
    public void A_missing_rating_is_not_valid()
    {
        Assert.False(ReviewRules.IsValidRating(null));
    }

    [Fact]
    public void The_edit_window_is_7_days_from_creation()
    {
        Assert.Equal(Created.AddDays(7), ReviewRules.EditableUntil(Created));
    }

    [Fact]
    public void A_review_can_be_edited_until_the_last_moment_of_day_7()
    {
        var until = ReviewRules.EditableUntil(Created);

        Assert.True(ReviewRules.CanEdit(Created, Created));
        Assert.True(ReviewRules.CanEdit(Created, Created.AddDays(6)));
        Assert.True(ReviewRules.CanEdit(Created, until.AddTicks(-1)));
        Assert.True(ReviewRules.CanEdit(Created, until));
        Assert.False(ReviewRules.CanEdit(Created, until.AddTicks(1)));
        Assert.False(ReviewRules.CanEdit(Created, Created.AddDays(30)));
    }

    [Theory]
    [InlineData(0, 0, 7)]      // just sent
    [InlineData(1, 0, 6)]
    [InlineData(6, 0, 1)]
    [InlineData(6, 23, 1)]     // the last day still counts as 1 day left
    [InlineData(7, 0, 0)]      // the window just closed
    [InlineData(9, 0, 0)]
    public void Days_left_are_rounded_up_and_never_negative(int days, int hours, int expected)
    {
        var now = Created.AddDays(days).AddHours(hours);

        Assert.Equal(expected, ReviewRules.DaysLeft(Created, now));
    }

    [Fact]
    public void The_average_of_no_reviews_is_zero()
    {
        Assert.Equal(0m, ReviewRules.Average(Array.Empty<int>()));
    }

    [Theory]
    [InlineData(new[] { 5 }, 5.00)]
    [InlineData(new[] { 5, 4 }, 4.50)]
    [InlineData(new[] { 5, 5, 4 }, 4.67)]
    [InlineData(new[] { 1, 2 }, 1.50)]
    [InlineData(new[] { 5, 5, 5, 5, 5, 4, 4, 4 }, 4.63)] // 4.625 rounds away from zero, not to even
    public void The_average_is_rounded_to_two_decimals(int[] ratings, double expected)
    {
        Assert.Equal((decimal)expected, ReviewRules.Average(ratings));
    }

    [Fact]
    public void The_comment_limit_matches_the_data_model()
    {
        Assert.Equal(300, ReviewRules.MaxCommentLength);
    }
}
