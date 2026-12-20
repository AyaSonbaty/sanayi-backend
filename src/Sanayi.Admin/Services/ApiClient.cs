using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Sanayi.Admin.Models;

namespace Sanayi.Admin.Services;

public class ApiResult
{
    public bool Ok { get; init; }
    public int Status { get; init; }
    public string? Code { get; init; }
    public bool NetworkError { get; init; }
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; init; } =
        new Dictionary<string, string[]>();

    /// <summary>The session is no longer valid (access token expired and refresh failed).</summary>
    public bool SessionExpired => Status == (int)HttpStatusCode.Unauthorized;
}

public sealed class ApiResult<T> : ApiResult
{
    public T? Data { get; init; }
}

public sealed class FileBlob
{
    public byte[] Bytes { get; init; } = Array.Empty<byte>();
    public string ContentType { get; init; } = "application/octet-stream";
}

/// <summary>
/// Talks to the Sanayi REST API exactly like the Flutter app does: Bearer access token,
/// one automatic refresh on 401, errors read from application/problem+json.
/// Tokens live in the (encrypted) auth cookie, never in the browser's JavaScript.
/// </summary>
public sealed class ApiClient
{
    private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    private const string Prefix = "api/v1/";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _accessor;
    private readonly ILogger<ApiClient> _log;

    private string? _accessToken;
    private bool _tokenLoaded;

    public ApiClient(HttpClient http, IHttpContextAccessor accessor, ILogger<ApiClient> log)
    {
        _http = http;
        _accessor = accessor;
        _log = log;
    }

    private HttpContext Ctx =>
        _accessor.HttpContext ?? throw new InvalidOperationException("No active HTTP request.");

    // ------------------------------------------------------------------ auth

    public Task<ApiResult<AuthResponse>> LoginAsync(string email, string password, CancellationToken ct = default) =>
        CallAsync<AuthResponse>(HttpMethod.Post, "auth/admin-login", new LoginBody(email, password), false, ct);

    /// <summary>Revokes the refresh token on the server (best effort, errors are ignored by the caller).</summary>
    public Task<ApiResult<object>> LogoutAsync(string refreshToken, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Post, "auth/logout", new LogoutBody(refreshToken), false, ct);

    // ------------------------------------------------------------------ admin endpoints

    public Task<ApiResult<AdminDashboardDto>> GetDashboardAsync(CancellationToken ct = default) =>
        CallAsync<AdminDashboardDto>(HttpMethod.Get, "admin/dashboard", null, true, ct);

    public Task<ApiResult<AdminQueuePage>> GetQueueAsync(
        string status, string? q, int page, int pageSize, CancellationToken ct = default)
    {
        var url = $"admin/verification?status={Uri.EscapeDataString(status)}&page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(q))
        {
            url += "&q=" + Uri.EscapeDataString(q.Trim());
        }
        return CallAsync<AdminQueuePage>(HttpMethod.Get, url, null, true, ct);
    }

    public Task<ApiResult<AdminWorkerFileDto>> GetWorkerFileAsync(Guid workerId, CancellationToken ct = default) =>
        CallAsync<AdminWorkerFileDto>(HttpMethod.Get, $"admin/verification/{workerId}", null, true, ct);

    public Task<ApiResult<object>> ApproveAsync(Guid workerId, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Post, $"admin/verification/{workerId}/approve", null, true, ct);

    public Task<ApiResult<object>> RequestCorrectionAsync(Guid workerId, CorrectionBody body, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Post, $"admin/verification/{workerId}/request-correction", body, true, ct);

    public Task<ApiResult<object>> RejectAsync(Guid workerId, string reason, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Post, $"admin/verification/{workerId}/reject", new RejectBody(reason), true, ct);

    public Task<ApiResult<FileBlob>> GetWorkerPhotoAsync(Guid workerId, CancellationToken ct = default) =>
        GetFileAsync($"admin/verification/{workerId}/photo", ct);

    public Task<ApiResult<FileBlob>> GetDocumentAsync(Guid workerId, Guid documentId, CancellationToken ct = default) =>
        GetFileAsync($"admin/verification/{workerId}/documents/{documentId}", ct);

    private async Task<ApiResult<FileBlob>> GetFileAsync(string path, CancellationToken ct)
    {
        try
        {
            using var resp = await SendAsync(HttpMethod.Get, path, null, true, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return await FailAsync<FileBlob>(resp, ct);
            }

            var blob = new FileBlob
            {
                Bytes = await resp.Content.ReadAsByteArrayAsync(ct),
                ContentType = resp.Content.Headers.ContentType?.MediaType ?? "application/octet-stream"
            };
            return new ApiResult<FileBlob> { Ok = true, Status = (int)resp.StatusCode, Data = blob };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Network<FileBlob>(ex);
        }
    }

    public Task<ApiResult<List<AdminCategoryDto>>> GetCategoriesAsync(CancellationToken ct = default) =>
        CallAsync<List<AdminCategoryDto>>(HttpMethod.Get, "admin/categories", null, true, ct);

    public Task<ApiResult<object>> CreateCategoryAsync(SaveCategoryBody body, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Post, "admin/categories", body, true, ct);

    public Task<ApiResult<object>> UpdateCategoryAsync(Guid id, SaveCategoryBody body, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Put, $"admin/categories/{id}", body, true, ct);

    public Task<ApiResult<object>> SetCategoryActiveAsync(Guid id, bool isActive, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Patch, $"admin/categories/{id}/active", new SetActiveBody(isActive), true, ct);

    public Task<ApiResult<AdminReportPage>> GetReportsAsync(int page, int pageSize, CancellationToken ct = default) =>
        CallAsync<AdminReportPage>(HttpMethod.Get, $"admin/reports?page={page}&pageSize={pageSize}", null, true, ct);

    public Task<ApiResult<object>> SuspendUserAsync(Guid userId, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Post, $"admin/users/{userId}/suspend", null, true, ct);

    public Task<ApiResult<object>> ReactivateUserAsync(Guid userId, CancellationToken ct = default) =>
        CallAsync<object>(HttpMethod.Post, $"admin/users/{userId}/reactivate", null, true, ct);

    // ------------------------------------------------------------------ plumbing

    private async Task<ApiResult<T>> CallAsync<T>(
        HttpMethod method, string path, object? body, bool auth, CancellationToken ct)
    {
        try
        {
            using var resp = await SendAsync(method, path, body, auth, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return await FailAsync<T>(resp, ct);
            }

            T? data = default;
            if (resp.StatusCode != HttpStatusCode.NoContent && resp.Content.Headers.ContentLength != 0)
            {
                try
                {
                    data = await resp.Content.ReadFromJsonAsync<T>(Json, ct);
                }
                catch (JsonException ex)
                {
                    _log.LogWarning(ex, "Unexpected response body from {Path}", path);
                }
            }

            return new ApiResult<T> { Ok = true, Status = (int)resp.StatusCode, Data = data };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Network<T>(ex);
        }
    }

    private ApiResult<T> Network<T>(Exception ex)
    {
        _log.LogWarning(ex, "API is unreachable");
        var timeout = ex is TaskCanceledException;
        return new ApiResult<T> { Ok = false, Status = 0, NetworkError = true, Code = timeout ? "timeout" : "network" };
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, object? body, bool auth, CancellationToken ct)
    {
        var resp = await SendOnceAsync(method, path, body, auth, ct);
        if (auth && resp.StatusCode == HttpStatusCode.Unauthorized && await TryRefreshAsync(ct))
        {
            resp.Dispose();
            resp = await SendOnceAsync(method, path, body, auth, ct);
        }
        return resp;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        HttpMethod method, string path, object? body, bool auth, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, Prefix + path);
        if (body != null)
        {
            req.Content = JsonContent.Create(body, body.GetType(), null, Json);
        }
        else if (method == HttpMethod.Post)
        {
            // Some servers reject a POST without a Content-Length; send an empty JSON body instead.
            req.Content = new StringContent(string.Empty);
            req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }

        if (auth)
        {
            var token = await GetAccessTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        if (!_tokenLoaded)
        {
            _accessToken = await Ctx.GetTokenAsync(Scheme, "access_token");
            _tokenLoaded = true;
        }
        return _accessToken;
    }

    /// <summary>Exchanges the refresh token for a new pair and rewrites the auth cookie.</summary>
    private async Task<bool> TryRefreshAsync(CancellationToken ct)
    {
        var auth = await Ctx.AuthenticateAsync(Scheme);
        if (!auth.Succeeded || auth.Principal == null || auth.Properties == null)
        {
            return false;
        }

        var refreshToken = auth.Properties.GetTokenValue("refresh_token");
        if (string.IsNullOrEmpty(refreshToken))
        {
            return false;
        }

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, Prefix + "auth/refresh")
            {
                Content = JsonContent.Create(new RefreshBody(refreshToken), typeof(RefreshBody), null, Json)
            };
            using var resp = await _http.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return false;
            }

            var fresh = await resp.Content.ReadFromJsonAsync<AuthResponse>(Json, ct);
            if (fresh == null || string.IsNullOrEmpty(fresh.AccessToken) || string.IsNullOrEmpty(fresh.RefreshToken))
            {
                return false;
            }

            AuthTokens.Store(auth.Properties, fresh);
            _accessToken = fresh.AccessToken;
            _tokenLoaded = true;

            if (!Ctx.Response.HasStarted)
            {
                await Ctx.SignInAsync(Scheme, auth.Principal, auth.Properties);
            }
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _log.LogWarning(ex, "Token refresh failed");
            return false;
        }
    }

    private static async Task<ApiResult<T>> FailAsync<T>(HttpResponseMessage resp, CancellationToken ct)
    {
        string? code = null;
        var errors = new Dictionary<string, string[]>();

        try
        {
            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String)
                {
                    code = c.GetString();
                }

                if (doc.RootElement.TryGetProperty("errors", out var e) && e.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in e.EnumerateObject())
                    {
                        if (prop.Value.ValueKind != JsonValueKind.Array)
                        {
                            continue;
                        }

                        errors[prop.Name] = prop.Value.EnumerateArray()
                            .Where(x => x.ValueKind == JsonValueKind.String)
                            .Select(x => x.GetString() ?? string.Empty)
                            .ToArray();
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Body was empty or not JSON: the status code alone is enough.
        }

        return new ApiResult<T>
        {
            Ok = false,
            Status = (int)resp.StatusCode,
            Code = code,
            FieldErrors = errors
        };
    }
}

/// <summary>Reads and writes the API tokens kept inside the auth cookie's properties.</summary>
public static class AuthTokens
{
    public static void Store(AuthenticationProperties props, AuthResponse auth)
    {
        props.StoreTokens(new[]
        {
            new AuthenticationToken { Name = "access_token", Value = auth.AccessToken ?? string.Empty },
            new AuthenticationToken { Name = "refresh_token", Value = auth.RefreshToken ?? string.Empty },
            new AuthenticationToken
            {
                Name = "expires_at",
                Value = auth.AccessTokenExpiresAt.ToUniversalTime().ToString("o", System.Globalization.CultureInfo.InvariantCulture)
            }
        });
    }
}
