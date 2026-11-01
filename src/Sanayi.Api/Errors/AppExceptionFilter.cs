using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sanayi.Application.Common;

namespace Sanayi.Api.Errors;

/// <summary>
/// Turns an AppException thrown inside a controller call into application/problem+json with the stable "code"
/// (and "errors", "attemptsLeft", "retryAfterSeconds" when present).
/// </summary>
public sealed class AppExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not AppException app) return;

        var problem = new ProblemDetails
        {
            Status = app.StatusCode,
            Title = app.Code
        };
        problem.Extensions["code"] = app.Code;
        if (app.Errors is not null) problem.Extensions["errors"] = app.Errors;
        foreach (var item in app.Extensions) problem.Extensions[item.Key] = item.Value;

        context.Result = new ObjectResult(problem)
        {
            StatusCode = app.StatusCode,
            ContentTypes = { "application/problem+json" }
        };
        context.ExceptionHandled = true;
    }
}