using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Bookings;
using Sanayi.Application.Common;
using Sanayi.Application.Files;
using Sanayi.Application.Workers;
using Sanayi.Domain.Entities;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class BookingPhotoService : IBookingPhotoService
{
    private const int MaxNameLength = 255;

    private readonly SanayiDbContext _db;
    private readonly IFileStorage _storage;
    private readonly IClock _clock;

    public BookingPhotoService(SanayiDbContext db, IFileStorage storage, IClock clock)
    {
        _db = db;
        _storage = storage;
        _clock = clock;
    }

    public async Task<BookingPhotoDto> AddAsync(
        Guid customerId, Guid bookingId, string fileName, byte[] content, CancellationToken ct)
    {
        // The party check comes first, so a stranger learns nothing about the booking (404 either way).
        var booking = await _db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(b => new { b.CustomerId, b.WorkerId, b.Status })
            .FirstOrDefaultAsync(ct);

        if (booking is null || (booking.CustomerId != customerId && booking.WorkerId != customerId))
            throw new AppException(404, ErrorCodes.NotFound);

        // Only the customer attaches photos.
        if (booking.CustomerId != customerId) throw AppException.Forbidden();

        if (content.Length > FileInspector.MaxBytes)
            throw new AppException(413, ErrorCodes.FileTooLarge);

        // The kind comes from the file's first bytes, never from the name the app sent.
        var kind = FileInspector.Detect(content);
        if (kind is null || !kind.IsImage)
            throw new AppException(400, ErrorCodes.FileTypeInvalid);

        var existing = await _db.BookingPhotos.CountAsync(p => p.BookingId == bookingId, ct);
        var refusal = BookingPhotoRules.RefusalFor(booking.Status, existing);
        if (refusal is not null) throw AppException.Conflict(refusal);

        var path = await _storage.SaveAsync(customerId, kind.Extension, content, ct);

        var photo = new BookingPhoto
        {
            Id = Guid.NewGuid(),
            BookingId = bookingId,
            FilePath = path,
            OriginalName = CleanName(fileName, kind.Extension),
            ContentType = kind.ContentType,
            SizeBytes = content.Length,
            CreatedAt = _clock.UtcNow
        };

        _db.BookingPhotos.Add(photo);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            _storage.Delete(path);
            throw;
        }

        return new BookingPhotoDto(photo.Id, photo.OriginalName, photo.ContentType, photo.SizeBytes);
    }

    public async Task<FileDownload> OpenAsync(Guid userId, Guid bookingId, Guid photoId, CancellationToken ct)
    {
        // Scoped by the booking's two sides: nobody else can open a photo, and a wrong id is just 404.
        var photo = await _db.BookingPhotos
            .AsNoTracking()
            .Where(p => p.Id == photoId
                        && p.BookingId == bookingId
                        && (p.Booking.CustomerId == userId || p.Booking.WorkerId == userId))
            .Select(p => new { p.FilePath, p.ContentType })
            .FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        var stream = _storage.TryOpenRead(photo.FilePath)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        return new FileDownload(stream, photo.ContentType);
    }

    private static string CleanName(string? fileName, string extension)
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (name.Length == 0) name = $"photo.{extension}";
        return name.Length > MaxNameLength ? name[..MaxNameLength] : name;
    }
}
