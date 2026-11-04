using System.Security.Claims;
using Sanayi.Application.Common;

namespace Sanayi.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The signed-in user's id (the "sub" claim of the access token).</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst("sub")?.Value, out var id)
            ? id
            : throw AppException.Unauthorized();
}
