using Sanayi.Domain.Enums;

namespace Sanayi.Infrastructure.Services;

internal static class EmailTemplates
{
    public static (string Subject, string Html) Otp(EmailOtpPurpose purpose, string code)
    {
        var isReset = purpose == EmailOtpPurpose.ResetPassword;

        var subject = isReset
            ? "رمز إعادة تعيين كلمة المرور | Sanayi password reset code"
            : "رمز تأكيد بريدك الإلكتروني | Sanayi verification code";

        var intro = isReset
            ? "استخدم هذا الرمز لاختيار كلمة مرور جديدة لحسابك في صنايعي."
            : "أهلًا بك في صنايعي. استخدم هذا الرمز لتأكيد بريدك الإلكتروني.";

        var english = isReset
            ? $"Your Sanayi password reset code is {code}. It is valid for 10 minutes."
            : $"Your Sanayi verification code is {code}. It is valid for 10 minutes.";

        var html = $"""
            <div dir="rtl" style="font-family:Tahoma,Arial,sans-serif;max-width:480px;margin:auto;padding:24px;background:#FAF4E4;color:#2B2A1E;line-height:1.7">
              <h2 style="color:#4A5C21;margin:0 0 12px">صنايعي</h2>
              <p style="margin:0 0 8px">{intro}</p>
              <p dir="ltr" style="font-size:32px;font-weight:bold;letter-spacing:8px;text-align:center;background:#FFFCF5;border-radius:12px;padding:16px;margin:16px 0">{code}</p>
              <p style="margin:0">الرمز صالح لمدة 10 دقائق. لا تشاركه مع أي شخص، وتجاهل هذه الرسالة إن لم تطلبه.</p>
              <hr style="border:none;border-top:1px solid #DAD2B8;margin:20px 0">
              <p dir="ltr" style="font-size:13px;color:#5B5A47;margin:0">{english}</p>
            </div>
            """;

        return (subject, html);
    }
}