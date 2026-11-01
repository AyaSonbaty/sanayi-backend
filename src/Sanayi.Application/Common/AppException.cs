using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sanayi.Application.Common;

/// <summary>
/// An expected failure (wrong code, email already used...). The API turns it into
/// application/problem+json with the stable "code" that the Flutter app translates.
/// </summary>
public class AppException : Exception
{
    public AppException(
        int statusCode,
        string code,
        IDictionary<string, string[]>? errors = null,
        IDictionary<string, object?>? extensions = null)
        : base(code)
    {
        StatusCode = statusCode;
        Code = code;
        Errors = errors;
        Extensions = extensions ?? new Dictionary<string, object?>();
    }

    public int StatusCode { get; }
    public string Code { get; }

    /// <summary>Field errors, for example { "email": ["invalid"] }. The app shows the matching message under each field.</summary>
    public IDictionary<string, string[]>? Errors { get; }

    /// <summary>Extra values returned next to the code (attemptsLeft, retryAfterSeconds).</summary>
    public IDictionary<string, object?> Extensions { get; }

    public static AppException Validation(IDictionary<string, string[]> errors) =>
        new(400, ErrorCodes.ValidationFailed, errors);

    public static AppException Validation(string field, string error) =>
        new(400, ErrorCodes.ValidationFailed,
            new Dictionary<string, string[]> { [field] = new[] { error } });

    public static AppException Unauthorized(string code = ErrorCodes.Unauthorized) => new(401, code);

    public static AppException Forbidden(string code = ErrorCodes.Forbidden) => new(403, code);

    public static AppException Conflict(string code) => new(409, code);
}