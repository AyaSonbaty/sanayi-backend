namespace Sanayi.Application.Abstractions;

/// <summary>
/// Private file storage. Files live outside wwwroot, so the only way to read one is through an
/// authorized API endpoint. Paths returned here are relative and safe to store in the database.
/// </summary>
public interface IFileStorage
{
    /// <summary>Saves the bytes under a random name and returns the relative path ("{ownerId}/{guid}.ext").</summary>
    /// <param name="extension">Without the dot, for example "jpg".</param>
    Task<string> SaveAsync(Guid ownerId, string extension, byte[] content, CancellationToken ct);

    /// <summary>Opens the file for reading, or returns null when it does not exist (or the path is unsafe).</summary>
    Stream? TryOpenRead(string relativePath);

    /// <summary>Best-effort delete. Never throws.</summary>
    void Delete(string relativePath);
}
