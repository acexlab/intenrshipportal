using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Net;

namespace backend.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void SendOtpEmail(string toEmail, string otp)
        {
            SendEmail(
                toEmail,
                "Verify your Internship Portal email",
                BuildEmailLayout(
                    "Email verification",
                    "Confirm your account",
                    $"""
                    <p style="margin:0 0 18px 0;color:#475569;font-size:15px;line-height:24px;">
                        Use the verification code below to complete your Internship Portal registration.
                    </p>
                    {BuildOtpBlock("Verification code", otp, "#eff6ff", "#bfdbfe", "#2563eb")}
                    <p style="margin:18px 0 0 0;color:#64748b;font-size:14px;line-height:22px;">
                        This code expires in 10 minutes. If you did not request this email, you can safely ignore it.
                    </p>
                    """));
        }

        public void SendPasswordResetOtpEmail(string toEmail, string otp)
        {
            SendEmail(
                toEmail,
                "Reset your Internship Portal password",
                BuildEmailLayout(
                    "Password reset",
                    "Reset your password",
                    $"""
                    <p style="margin:0 0 18px 0;color:#475569;font-size:15px;line-height:24px;">
                        We received a request to reset the password for your Internship Portal account.
                        Use the code below to choose a new password.
                    </p>
                    {BuildOtpBlock("Password reset code", otp, "#fff7ed", "#fed7aa", "#c2410c")}
                    <p style="margin:18px 0 0 0;color:#64748b;font-size:14px;line-height:22px;">
                        This code expires in 10 minutes. If you did not ask to reset your password, ignore this email and your password will stay unchanged.
                    </p>
                    """));
        }

        public void SendApplicationSelectedEmail(
            string toEmail,
            string studentName,
            string internshipTitle,
            string company,
            string location,
            DateTime startDate,
            DateTime endDate)
        {
            SendEmail(
                toEmail,
                $"You have been selected for {internshipTitle}",
                BuildEmailLayout(
                    "Application selected",
                    $"Congratulations, {studentName}",
                    $"""
                    <p style="margin:0 0 18px 0;color:#475569;font-size:15px;line-height:24px;">
                        Great news. Your application for <strong style="color:#0f172a;">{Encode(internshipTitle)}</strong> has been selected.
                    </p>
                    {BuildDetailTable(new[]
                    {
                        ("Internship", internshipTitle),
                        ("Company", company),
                        ("Location", location),
                        ("Duration", $"{startDate:dd MMM yyyy} - {endDate:dd MMM yyyy}")
                    })}
                    <p style="margin:18px 0 0 0;color:#64748b;font-size:14px;line-height:22px;">
                        Please keep checking the portal for updates, materials, certificates, and feedback availability.
                    </p>
                    """));
        }

        public void SendCertificateEmail(
            string toEmail,
            string studentName,
            string internshipTitle,
            byte[] certificatePdf,
            string fileName)
        {
            SendEmail(
                toEmail,
                $"Certificate for {internshipTitle}",
                BuildEmailLayout(
                    "Certificate issued",
                    $"Well done, {studentName}",
                    $"""
                    <p style="margin:0 0 18px 0;color:#475569;font-size:15px;line-height:24px;">
                        Your certificate for <strong style="color:#0f172a;">{Encode(internshipTitle)}</strong> is attached as a PDF.
                    </p>
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="margin:20px 0;border-collapse:collapse;">
                        <tr>
                            <td style="padding:16px 18px;background:#f0fdf4;border:1px solid #bbf7d0;color:#166534;font-size:14px;line-height:22px;font-weight:700;">
                                Certificate PDF attached
                            </td>
                        </tr>
                    </table>
                    <p style="margin:0;color:#64748b;font-size:14px;line-height:22px;">
                        You can also download it from your Internship Portal dashboard when certificates are available.
                    </p>
                    """),
                certificatePdf,
                fileName);
        }

        private static string BuildEmailLayout(string eyebrow, string heading, string body)
        {
            return $"""
            <!doctype html>
            <html lang="en">
            <head>
                <meta http-equiv="Content-Type" content="text/html; charset=utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1.0">
            </head>
            <body style="margin:0;padding:0;background:#f1f5f9;font-family:Arial,Helvetica,sans-serif;-webkit-text-size-adjust:100%;-ms-text-size-adjust:100%;">
                <div style="display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;">
                    {Encode(eyebrow)} from Internship Portal.
                </div>
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="width:100%;background:#f1f5f9;border-collapse:collapse;">
                    <tr>
                        <td align="center" style="padding:32px 14px;">
                            <table role="presentation" width="620" cellspacing="0" cellpadding="0" border="0" style="width:100%;max-width:620px;background:#ffffff;border-collapse:separate;border-spacing:0;border:1px solid #e2e8f0;">
                                <tr>
                                    <td style="padding:28px 32px;background:#0f172a;">
                                        <p style="margin:0;color:#93c5fd;font-size:12px;line-height:18px;font-weight:700;text-transform:uppercase;letter-spacing:1px;">
                                            {Encode(eyebrow)}
                                        </p>
                                        <h1 style="margin:10px 0 0 0;color:#ffffff;font-size:26px;line-height:34px;font-weight:800;">
                                            {Encode(heading)}
                                        </h1>
                                        <p style="margin:8px 0 0 0;color:#cbd5e1;font-size:14px;line-height:20px;">
                                            Internship Portal
                                        </p>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:30px 32px;background:#ffffff;">
                                        {body}
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:18px 32px;background:#f8fafc;border-top:1px solid #e2e8f0;color:#64748b;font-size:12px;line-height:19px;">
                                        This is an automated email from Internship Portal. Please do not reply to this message.
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;
        }

        private static string BuildOtpBlock(
            string label,
            string otp,
            string background,
            string border,
            string accent)
        {
            return $"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="margin:22px 0;border-collapse:collapse;">
                <tr>
                    <td align="center" style="padding:22px;background:{background};border:1px solid {border};">
                        <p style="margin:0 0 10px 0;color:{accent};font-size:12px;line-height:18px;font-weight:800;text-transform:uppercase;letter-spacing:1px;">
                            {Encode(label)}
                        </p>
                        <p style="margin:0;color:#0f172a;font-size:38px;line-height:42px;font-weight:800;letter-spacing:6px;">
                            {Encode(otp)}
                        </p>
                    </td>
                </tr>
            </table>
            """;
        }

        private static string BuildDetailTable(IEnumerable<(string Label, string Value)> rows)
        {
            var rowHtml = string.Join(
                string.Empty,
                rows.Select(row => $"""
                <tr>
                    <td width="140" valign="top" style="padding:13px 16px;border-bottom:1px solid #e2e8f0;color:#64748b;font-size:13px;line-height:20px;font-weight:700;">
                        {Encode(row.Label)}
                    </td>
                    <td valign="top" style="padding:13px 16px;border-bottom:1px solid #e2e8f0;color:#0f172a;font-size:14px;line-height:20px;font-weight:700;">
                        {Encode(row.Value)}
                    </td>
                </tr>
                """));

            return $"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="margin:22px 0;border:1px solid #e2e8f0;border-collapse:collapse;">
                {rowHtml}
            </table>
            """;
        }

        private static string Encode(string value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }

        private void SendEmail(
            string toEmail,
            string subject,
            string htmlBody,
            byte[]? attachmentBytes = null,
            string? attachmentFileName = null)
        {
            var fromEmail = GetSetting(
                "EmailSettings:FromEmail",
                "EmailSettings:Email",
                "EmailSettings:SenderEmail",
                "MailSettings:Mail",
                "MailSettings:FromEmail",
                "Email:FromEmail",
                "Email:Email",
                "Email:SenderEmail",
                "Mail:FromEmail",
                "Smtp:FromEmail");

            var fromName = GetSetting(
                "EmailSettings:FromName",
                "MailSettings:DisplayName",
                "MailSettings:FromName",
                "Email:FromName",
                "Mail:FromName",
                "Smtp:FromName") ?? "Internship Portal";

            var host = GetSetting(
                "EmailSettings:SmtpServer",
                "EmailSettings:Host",
                "MailSettings:Host",
                "Email:Host",
                "Mail:Host",
                "Smtp:Host");

            var username = GetSetting(
                "EmailSettings:Username",
                "EmailSettings:Email",
                "EmailSettings:SenderEmail",
                "MailSettings:Mail",
                "MailSettings:UserName",
                "MailSettings:Username",
                "Email:Username",
                "Email:Email",
                "Email:SenderEmail",
                "Mail:Username",
                "Smtp:Username") ?? fromEmail;

            var password = GetSetting(
                "EmailSettings:Password",
                "EmailSettings:AppPassword",
                "MailSettings:Password",
                "Email:Password",
                "Email:AppPassword",
                "Mail:Password",
                "Smtp:Password");

            var port = GetIntSetting(
                587,
                "EmailSettings:Port",
                "MailSettings:Port",
                "Email:Port",
                "Mail:Port",
                "Smtp:Port");

            if (string.IsNullOrWhiteSpace(fromEmail) ||
                string.IsNullOrWhiteSpace(host) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Email settings are not configured.");
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, fromEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;

            var builder = new BodyBuilder
            {
                HtmlBody = htmlBody
            };

            if (attachmentBytes != null && attachmentBytes.Length > 0)
            {
                builder.Attachments.Add(
                    string.IsNullOrWhiteSpace(attachmentFileName) ? "certificate.pdf" : attachmentFileName,
                    attachmentBytes,
                    ContentType.Parse("application/pdf"));
            }

            message.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            client.Connect(host, port, SecureSocketOptions.StartTlsWhenAvailable);
            client.Authenticate(username, password);
            client.Send(message);
            client.Disconnect(true);
        }

        private string? GetSetting(params string[] keys)
        {
            foreach (var key in keys)
            {
                var value = _configuration[key];

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return null;
        }

        private int GetIntSetting(int fallback, params string[] keys)
        {
            foreach (var key in keys)
            {
                if (int.TryParse(_configuration[key], out var value))
                {
                    return value;
                }
            }

            return fallback;
        }
    }
}
