using Microsoft.AspNetCore.Mvc;
using Sanayi.Application.Workers;

namespace Sanayi.Api.Controllers;

/// <summary>Shared by every controller that streams a private file.</summary>
public abstract class FileServingControllerBase : ControllerBase
{
    /// <summary>
    /// Streams the file inline. Nothing is cached anywhere, and the browser is told not to guess the type,
    /// so a document can never be reinterpreted as something executable.
    /// </summary>
    protected FileStreamResult ServeFile(FileDownload file)
    {
        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Content, file.ContentType);
    }
}
