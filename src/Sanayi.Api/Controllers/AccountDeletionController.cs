using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanayi.Api.Extensions;
using Sanayi.Application.Account;

namespace Sanayi.Api.Controllers;

/// <summary>
/// <c>POST /api/v1/me/delete-account</c>. A POST with the password in the body (a DELETE body is dropped by
/// some proxies). <c>GET /me</c> (MeController) and <c>PUT /me</c> (AccountController) are not touched.
/// </summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
public class AccountDeletionController : ControllerBase
{
    private readonly IAccountDeletionService _deletion;

    public AccountDeletionController(IAccountDeletionService deletion) => _deletion = deletion;

    /// <summary>Answers 204. Wrong password = 400 (password: incorrect). Open bookings = 409 account_has_active_bookings.</summary>
    [HttpPost("delete-account")]
    public async Task<IActionResult> DeleteAccount(DeleteAccountRequest request, CancellationToken ct)
    {
        await _deletion.DeleteAsync(User.GetUserId(), request, ct);
        return NoContent();
    }
}
