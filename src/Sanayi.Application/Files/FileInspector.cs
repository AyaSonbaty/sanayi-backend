namespace Sanayi.Application.Files;

/// <summary>What a file really is, decided from its first bytes (never from the name the client sent).</summary>
public sealed record FileKind(string Extension, string ContentType, bool IsImage);

public static class FileInspector
{
    /// <summary>Maximum accepted upload size: 5 MB.</summary>
    public const int MaxBytes = 5 * 1024 * 1024;

    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly byte[] Pdf = { 0x25, 0x50, 0x44, 0x46, 0x2D }; // "%PDF-"

    /// <summary>Returns the detected kind (JPG, PNG or PDF), or null when the content is anything else.</summary>
    public static FileKind? Detect(byte[] content)
    {
        if (StartsWith(content, Jpeg)) return new FileKind("jpg", "image/jpeg", true);
        if (StartsWith(content, Png)) return new FileKind("png", "image/png", true);
        if (StartsWith(content, Pdf)) return new FileKind("pdf", "application/pdf", false);
        return null;
    }

    private static bool StartsWith(byte[] content, byte[] signature)
    {
        if (content.Length < signature.Length) return false;
        for (var i = 0; i < signature.Length; i++)
        {
            if (content[i] != signature[i]) return false;
        }

        return true;
    }
}
