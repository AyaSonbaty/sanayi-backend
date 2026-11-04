using Microsoft.EntityFrameworkCore;
using Sanayi.Application.Abstractions;
using Sanayi.Application.Common;
using Sanayi.Application.Files;
using Sanayi.Application.Workers;
using Sanayi.Domain.Entities;
using Sanayi.Domain.Enums;
using Sanayi.Infrastructure.Persistence;

namespace Sanayi.Infrastructure.Services;

public sealed class WorkerDocumentService : IWorkerDocumentService
{
    private const int MaxNameLength = 255;

    private readonly SanayiDbContext _db;
    private readonly IFileStorage _storage;
    private readonly IClock _clock;

    public WorkerDocumentService(SanayiDbContext db, IFileStorage storage, IClock clock)
    {
        _db = db;
        _storage = storage;
        _clock = clock;
    }

    // -------------------------------------------------------------- documents

    public async Task<WorkerDocumentDto> UploadDocumentAsync(
        Guid userId, string? type, string fileName, byte[] content, CancellationToken ct)
    {
        if (!Enum.TryParse<DocumentType>(type, true, out var docType) || !Enum.IsDefined(docType))
            throw AppException.Validation("type", "invalid");

        var kind = Validate(content);

        var profile = await GetOrCreateProfileAsync(userId, ct);
        EnsureDocumentsEditable(profile);

        var existing = profile.Documents.FirstOrDefault(d => d.Type == docType);
        if (existing is not null && IsLockedByAcceptance(profile, existing))
            throw new AppException(409, ErrorCodes.VerificationInvalidState);

        var newPath = await _storage.SaveAsync(userId, kind.Extension, content, ct);
        var oldPath = existing?.FilePath;

        WorkerDocument doc;
        if (existing is null)
        {
            doc = new WorkerDocument { Id = Guid.NewGuid(), WorkerId = userId, Type = docType };
            _db.WorkerDocuments.Add(doc);
        }
        else
        {
            doc = existing;
        }

        doc.FilePath = newPath;
        doc.OriginalName = CleanName(fileName);
        doc.ContentType = kind.ContentType;
        doc.SizeBytes = content.Length;
        doc.Status = DocumentStatus.Pending;
        doc.Note = null;
        doc.UploadedAt = _clock.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            _storage.Delete(newPath);
            throw;
        }

        if (!string.IsNullOrEmpty(oldPath)) _storage.Delete(oldPath);
        return WorkerAccess.ToDto(doc);
    }

    public async Task DeleteDocumentAsync(Guid userId, Guid documentId, CancellationToken ct)
    {
        await WorkerAccess.LoadWorkerUserAsync(_db, userId, ct);

        var profile = await _db.WorkerProfiles
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        EnsureDocumentsEditable(profile);

        var doc = profile.Documents.FirstOrDefault(d => d.Id == documentId)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        if (IsLockedByAcceptance(profile, doc))
            throw new AppException(409, ErrorCodes.VerificationInvalidState);

        var path = doc.FilePath;
        _db.WorkerDocuments.Remove(doc);
        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrEmpty(path)) _storage.Delete(path);
    }

    public async Task<FileDownload> OpenDocumentAsync(Guid userId, Guid documentId, CancellationToken ct)
    {
        // Scoped by WorkerId: a worker can only ever open their own files.
        var doc = await _db.WorkerDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.WorkerId == userId, ct)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        var stream = _storage.TryOpenRead(doc.FilePath)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        return new FileDownload(stream, doc.ContentType);
    }

    // ------------------------------------------------------------------ photo

    public async Task<PhotoResultDto> SetPhotoAsync(
        Guid userId, string fileName, byte[] content, CancellationToken ct)
    {
        var kind = Validate(content);
        if (!kind.IsImage) throw new AppException(400, ErrorCodes.FileTypeInvalid);

        var profile = await GetOrCreateProfileAsync(userId, ct);
        if (profile.VerificationStatus == VerificationStatus.UnderReview)
            throw new AppException(409, ErrorCodes.ProfileLocked);

        var newPath = await _storage.SaveAsync(userId, kind.Extension, content, ct);
        var oldPath = profile.PhotoPath;
        profile.PhotoPath = newPath;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            _storage.Delete(newPath);
            throw;
        }

        if (!string.IsNullOrEmpty(oldPath)) _storage.Delete(oldPath);
        return new PhotoResultDto(true);
    }

    public async Task<FileDownload> OpenPhotoAsync(Guid userId, CancellationToken ct)
    {
        var path = await _db.WorkerProfiles
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.PhotoPath)
            .FirstOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(path)) throw new AppException(404, ErrorCodes.NotFound);

        var stream = _storage.TryOpenRead(path)
            ?? throw new AppException(404, ErrorCodes.NotFound);

        // The extension was chosen from the file's magic bytes when it was saved.
        var contentType = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            ? "image/png"
            : "image/jpeg";

        return new FileDownload(stream, contentType);
    }

    // ---------------------------------------------------------------- helpers

    private static FileKind Validate(byte[] content)
    {
        if (content.Length > FileInspector.MaxBytes)
            throw new AppException(413, ErrorCodes.FileTooLarge);

        return FileInspector.Detect(content)
            ?? throw new AppException(400, ErrorCodes.FileTypeInvalid);
    }

    /// <summary>Documents can change in Draft, NeedsCorrection and Rejected. Not while a review is running.</summary>
    private static void EnsureDocumentsEditable(WorkerProfile profile)
    {
        switch (profile.VerificationStatus)
        {
            case VerificationStatus.UnderReview:
                throw new AppException(409, ErrorCodes.ProfileLocked);
            case VerificationStatus.Approved:
                throw new AppException(409, ErrorCodes.VerificationInvalidState);
        }
    }

    /// <summary>When correction is requested, documents the admin accepted must stay as they are.</summary>
    private static bool IsLockedByAcceptance(WorkerProfile profile, WorkerDocument doc) =>
        profile.VerificationStatus == VerificationStatus.NeedsCorrection
        && doc.Status == DocumentStatus.Accepted;

    private async Task<WorkerProfile> GetOrCreateProfileAsync(Guid userId, CancellationToken ct)
    {
        var user = await WorkerAccess.LoadWorkerUserAsync(_db, userId, ct);

        var profile = await _db.WorkerProfiles
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

        if (profile is null)
        {
            profile = new WorkerProfile
            {
                UserId = userId,
                DisplayName = user.FullName,
                VerificationStatus = VerificationStatus.Draft
            };
            _db.WorkerProfiles.Add(profile);
        }

        return profile;
    }

    /// <summary>The client's file name is only a label for the screen. It never touches the disk.</summary>
    private static string CleanName(string? fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty).Trim();
        if (name.Length == 0) name = "document";
        return name.Length > MaxNameLength ? name[..MaxNameLength] : name;
    }
}
