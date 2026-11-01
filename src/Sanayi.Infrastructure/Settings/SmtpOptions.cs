namespace Sanayi.Infrastructure.Settings;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = "no-reply@sanayi.app";
    public string FromName { get; set; } = "صنايعي";
    public bool UseStartTls { get; set; } = true;
}