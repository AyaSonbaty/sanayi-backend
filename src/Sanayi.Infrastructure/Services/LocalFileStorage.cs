using Microsoft.Extensions.Options;
using Sanayi.Application.Abstractions;
using Sanayi.Infrastructure.Settings;

namespace Sanayi.Infrastructure.Services;

/// <summary>Stores files on the server's disk under {UploadsPath}/{ownerId}/{random}.{ext}.</summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<StorageOptions> options)
    {
        var configured = string.IsNullOrWhiteSpace(options.Value.UploadsPath)
            ? "uploads"
            : options.Value.UploadsPath;

        _root = Path.GetFullPath(configured);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Guid ownerId, string extension, byte[] content, CancellationToken ct)
    {
        var ext = extension.TrimStart('.').ToLowerInvariant();
        var relative = $"{ownerId:N}/{Guid.NewGuid():N}.{ext}";

        var full = Resolve(relative)
            ?? throw new InvalidOperationException("Could not resolve the upload path.");

        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllBytesAsync(full, content, ct);
        return relative;
    }

    public Stream? TryOpenRead(string relativePath)
    {
        var full = Resolve(relativePath);
        if (full is null || !File.Exists(full)) return null;

        try
        {
            return new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        catch (IOException)
        {
            return null;
        }
    }

    public void Delete(string relativePath)
    {
        try
        {
            var full = Resolve(relativePath);
            if (full is not null && File.Exists(full)) File.Delete(full);
        }
        catch (IOException)
        {
            // Best effort: an orphaned file is harmless and never reachable through the API.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Maps a stored relative path to a full path, refusing anything that escapes the uploads root.</summary>
    private string? Resolve(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;

        var full = Path.GetFullPath(Path.Combine(_root, relativePath));
        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar)
            ? _root
            : _root + Path.DirectorySeparatorChar;

        return full.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) ? full : null;
    }
}
