using System;
using Sanayi.Application.Common;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Services;
using Xunit;

namespace Sanayi.Tests;

public class BookingPhotoRulesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void A_pending_request_accepts_photos_up_to_the_limit(int existing)
    {
        Assert.Null(BookingPhotoRules.RefusalFor(BookingStatus.Pending, existing));
    }

    [Fact]
    public void The_fourth_photo_is_refused()
    {
        Assert.Equal(3, BookingPhotoRules.MaxPhotos);
        Assert.Equal(ErrorCodes.BookingPhotoLimit, BookingPhotoRules.RefusalFor(BookingStatus.Pending, 3));
    }

    [Theory]
    [InlineData(BookingStatus.Accepted)]
    [InlineData(BookingStatus.InProgress)]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Rejected)]
    [InlineData(BookingStatus.Cancelled)]
    public void Photos_can_only_be_added_while_the_request_is_pending(BookingStatus status)
    {
        Assert.Equal(ErrorCodes.BookingInvalidTransition, BookingPhotoRules.RefusalFor(status, 0));
    }

    [Fact]
    public void Every_status_is_decided_on_purpose()
    {
        // A new BookingStatus must be looked at here, not slip through by accident.
        Assert.Equal(6, Enum.GetValues<BookingStatus>().Length);
    }
}
