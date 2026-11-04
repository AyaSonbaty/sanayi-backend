namespace Sanayi.Infrastructure.Settings;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Folder that holds uploaded files. Keep it outside wwwroot. A relative path is resolved against the
    /// API's working directory; in development use an absolute path such as E:\sanayi-uploads.
    /// </summary>
    public string UploadsPath { get; set; } = "uploads";
}
