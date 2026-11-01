namespace Sanayi.Application.Abstractions;

/// <summary>
/// Sends email. Phase 1 adds the real implementation (MailKit over SMTP: Gmail app password or Mailtrap).
/// In Development the one-time code is also written to the API log, so you can sign up without opening a mailbox.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
