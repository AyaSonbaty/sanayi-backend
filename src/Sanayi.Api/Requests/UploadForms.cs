using Microsoft.AspNetCore.Http;

namespace Sanayi.Api.Requests;

/// <summary>multipart/form-data body of POST /worker/documents. Nullable so a missing part is a clean 400.</summary>
public sealed class UploadDocumentForm
{
    public IFormFile? File { get; set; }

    /// <summary>IdFront, IdBack or Proof.</summary>
    public string? Type { get; set; }
}

/// <summary>multipart/form-data body of POST /worker/photo.</summary>
public sealed class UploadPhotoForm
{
    public IFormFile? File { get; set; }
}
