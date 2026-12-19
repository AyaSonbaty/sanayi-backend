using System;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Services;
using Xunit;

namespace Sanayi.Tests;

public class AccountDeletionRulesTests
{
    [Theory]
    [InlineData(BookingStatus.Pending, true)]
    [InlineData(BookingStatus.Accepted, true)]
    [InlineData(BookingStatus.InProgress, true)]
    [InlineData(BookingStatus.Completed, false)]
    [InlineData(BookingStatus.Rejected, false)]
    [InlineData(BookingStatus.Cancelled, false)]
    public void Only_ongoing_bookings_block_account_deletion(BookingStatus status, bool blocks)
    {
        Assert.Equal(blocks, AccountDeletionRules.IsOpen(status));
    }

    [Fact]
    public void Every_status_is_covered_by_the_rule()
    {
        // A new BookingStatus must be decided here on purpose, not by accident.
        Assert.Equal(6, Enum.GetValues<BookingStatus>().Length);
    }

    [Fact]
    public void Deleted_email_is_unique_per_account_and_fits_the_column()
    {
        var first = AccountDeletionRules.DeletedEmail(Guid.NewGuid());
        var second = AccountDeletionRules.DeletedEmail(Guid.NewGuid());

        Assert.NotEqual(first, second);
        Assert.True(first.Length <= 256);
        Assert.EndsWith("@deleted.invalid", first);
    }

    [Fact]
    public void Deleted_name_is_shown_whole_not_shortened()
    {
        Assert.Equal(AccountDeletionRules.DeletedName, NameFormat.Short(AccountDeletionRules.DeletedName));
    }

    [Fact]
    public void Normal_names_are_still_shortened()
    {
        Assert.Equal("أحمد ح.", NameFormat.Short("أحمد محمد حسن"));
    }
}
