using Microsoft.Extensions.Logging;
using Sanayi.Application.Abstractions;

namespace Sanayi.Infrastructure.Services;

/// <summary>Used while SMTP is not configured: nothing is sent, the attempt is only logged.</summary>
public sealed class LogOnlyEmailSender : IEmailSender
{
    private readonly ILogger<LogOnlyEmailSender> _log;

    public LogOnlyEmailSender(ILogger<LogOnlyEmailSender> log) => _log = log;

    public Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        _log.LogWarning("SMTP is not configured, so no email was sent to {To} ({Subject}).", toEmail, subject);
        return Task.CompletedTask;
    }
}