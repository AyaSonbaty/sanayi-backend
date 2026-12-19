using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Account;
using Sanayi.Application.Common;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

/// <summary>
/// "Delete my account". The row stays (bookings and reviews of the other side point to it) but it is
/// emptied of everything personal. Everything changes in one SaveChanges, so it is all or nothing.
/// </summary>
public sealed class AccountDeletionService : IAccountDeletionService
{
    private readonly SanayiDbContext _db;
    private readonly IClock _clock;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IFileStorage _files;

    public AccountDeletionService(
        SanayiDbContext db,
        IClock clock,
        IPasswordHasher<User> hasher,
        IFileStorage files)
    {
        _db = db;
        _clock = clock;
        _hasher = hasher;
        _files = files;
    }

    public async Task DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken ct)
    {
        var password = request.Password ?? string.Empty;
        if (password.Length == 0) throw AppException.Validation("password", "required");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || !user.IsActive || user.Role == UserRole.Admin)
            throw AppException.Forbidden();

        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
            throw AppException.Validation("password", "incorrect");

        // Same statuses as AccountDeletionRules.IsOpen, written out so EF can translate them to SQL.
        var hasOpenBookings = await _db.Bookings.AnyAsync(b =>
            (b.CustomerId == userId || b.WorkerId == userId) &&
            (b.Status == BookingStatus.Pending ||
             b.Status == BookingStatus.Accepted ||
             b.Status == BookingStatus.InProgress), ct);
        if (hasOpenBookings) throw AppException.Conflict(ErrorCodes.AccountHasActiveBookings);

        var now = _clock.UtcNow;
        var filesToDelete = new List<string>();

        // Every device signs out.
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var token in tokens) token.RevokedAt = now;

        // Email codes and the account's own notifications have no value without the account.
        _db.EmailOtps.RemoveRange(await _db.EmailOtps.Where(o => o.UserId == userId).ToListAsync(ct));
        _db.Notifications.RemoveRange(await _db.Notifications.Where(n => n.UserId == userId).ToListAsync(ct));

        if (user.Role == UserRole.Worker)
        {
            var profile = await _db.WorkerProfiles
                .Include(p => p.Categories)
                .Include(p => p.Areas)
                .Include(p => p.Documents)
                .FirstOrDefaultAsync(p => p.UserId == userId, ct);

            if (profile is not null)
            {
                // ID papers and the photo are deleted from disk after the database change is saved.
                filesToDelete.AddRange(profile.Documents.Select(d => d.FilePath));
                if (!string.IsNullOrEmpty(profile.PhotoPath)) filesToDelete.Add(profile.PhotoPath);

                _db.WorkerDocuments.RemoveRange(profile.Documents);
                _db.WorkerCategories.RemoveRange(profile.Categories);
                _db.WorkerAreas.RemoveRange(profile.Areas);

                // The profile row stays for old bookings and reviews. Back to Draft, so it leaves the admin
                // queue and the "verified workers" count. Search already hides it (the account is inactive).
                profile.DisplayName = AccountDeletionRules.DeletedName;
                profile.Bio = null;
                profile.PhotoPath = null;
                profile.YearsExperience = 0;
                profile.PriceFrom = 0;
                profile.VerificationStatus = VerificationStatus.Draft;
                profile.SubmittedAt = null;
                profile.ReviewedAt = null;
                profile.AdminNote = null;
                profile.RejectionReason = null;
            }
        }
        else if (user.Role == UserRole.Customer)
        {
            // Only finished bookings are left here (open ones blocked the deletion). The worker keeps the record
            // without the customer's address.
            var bookings = await _db.Bookings.Where(b => b.CustomerId == userId).ToListAsync(ct);
            foreach (var booking in bookings) booking.Address = AccountDeletionRules.RemovedAddress;

            // The photos of the problem were the customer's own (inside their home), so they go too:
            // the rows now, the files from disk after the database change is saved.
            var photos = await _db.BookingPhotos.Where(p => p.Booking.CustomerId == userId).ToListAsync(ct);
            filesToDelete.AddRange(photos.Select(p => p.FilePath));
            _db.BookingPhotos.RemoveRange(photos);
        }

        user.FullName = AccountDeletionRules.DeletedName;
        user.Email = AccountDeletionRules.DeletedEmail(user.Id);
        user.Phone = null;
        user.AreaId = null;
        user.EmailConfirmed = false;
        user.IsActive = false;

        // A password nobody knows, so even a leaked placeholder email can never be used to sign in.
        user.PasswordHash = _hasher.HashPassword(user, $"{Guid.NewGuid():N}-Aa1");

        await _db.SaveChangesAsync(ct);

        // Best effort and never throws (IFileStorage.Delete).
        foreach (var path in filesToDelete) _files.Delete(path);
    }
}
