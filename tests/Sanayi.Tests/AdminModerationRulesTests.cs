using System;
using Sanayi.Application.Common;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Services;
using Xunit;

namespace Sanayi.Tests;

public class AdminModerationRulesTests
{
    [Fact]
    public void Customers_and_workers_can_be_suspended_and_restored()
    {
        Assert.Null(AdminModerationRules.RefusalFor(UserRole.Customer, "ahmed@example.com"));
        Assert.Null(AdminModerationRules.RefusalFor(UserRole.Worker, "mahmoud@example.com"));
    }

    [Fact]
    public void Admin_accounts_are_never_touched()
    {
        Assert.Equal(ErrorCodes.Forbidden, AdminModerationRules.RefusalFor(UserRole.Admin, "admin@sanayi.app"));
    }

    [Fact]
    public void A_deleted_account_cannot_be_suspended_or_restored()
    {
        var email = AccountDeletionRules.DeletedEmail(Guid.NewGuid());

        Assert.Equal(ErrorCodes.AccountDeleted, AdminModerationRules.RefusalFor(UserRole.Customer, email));
        Assert.Equal(ErrorCodes.AccountDeleted, AdminModerationRules.RefusalFor(UserRole.Worker, email));
    }

    [Fact]
    public void The_deleted_email_marker_matches_what_account_deletion_writes()
    {
        // If AccountDeletionRules ever changes its placeholder domain, this test fails on purpose.
        Assert.True(AdminModerationRules.IsDeletedAccount(AccountDeletionRules.DeletedEmail(Guid.NewGuid())));
    }

    [Theory]
    [InlineData("ahmed@example.com")]
    [InlineData("someone@deleted.invalid.example.com")]
    [InlineData("")]
    [InlineData(null)]
    public void Normal_emails_are_not_treated_as_deleted(string? email)
    {
        Assert.False(AdminModerationRules.IsDeletedAccount(email));
    }
}
