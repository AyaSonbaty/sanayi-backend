namespace Sanayi.Admin.Models;

// Request bodies sent to the API (serialized camelCase by the ApiClient).

public sealed record LoginBody(string Email, string Password);

public sealed record RefreshBody(string RefreshToken);

public sealed record LogoutBody(string RefreshToken);

public sealed record CorrectionDocBody(Guid Id, string? Note);

public sealed record CorrectionBody(string? Note, List<CorrectionDocBody> Documents);

public sealed record RejectBody(string Reason);

public sealed record SaveCategoryBody(string? NameAr, string? NameEn, string? IconName);

public sealed record SetActiveBody(bool IsActive);
