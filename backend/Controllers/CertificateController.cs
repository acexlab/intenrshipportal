using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Extensions;
using backend.Models;
using backend.Services;
using QRCoder;
using System.Globalization;
using System.Text;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CertificateController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public CertificateController(
            ApplicationDbContext context,
            IEmailService emailService,
            IConfiguration configuration)
        {
            _context = context;
            _emailService = emailService;
            _configuration = configuration;
        }

        [Authorize(Roles = "student")]
        [HttpGet("internship/{internshipId}/download")]
        public IActionResult DownloadMyCertificate(int internshipId)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new { success = false, message = "Invalid token" });
            }

            var payload = GetCertificatePayload(internshipId, userId);

            if (payload == null)
            {
                return BadRequest(new { success = false, message = "Certificate is not available yet" });
            }

            var certificate = GetOrCreateCertificate(payload);
            var pdf = BuildCertificatePdf(certificate, BuildVerificationUrl(certificate.VerificationCode));

            return File(pdf, "application/pdf", $"{payload.InternshipTitle}-certificate.pdf");
        }

        [Authorize(Roles = "admin")]
        [HttpPost("application/{applicationId}/email")]
        public IActionResult EmailApplicantCertificate(int applicationId)
        {
            var application = _context.Applications
                .Include(x => x.User)
                .Include(x => x.Internship)
                .FirstOrDefault(x => x.Id == applicationId);

            if (application == null || application.User == null || application.Internship == null)
            {
                return NotFound(new { success = false, message = "Application not found" });
            }

            var payload = GetCertificatePayload(application.InternshipId, application.UserId);

            if (payload == null)
            {
                return BadRequest(new { success = false, message = "Certificate is not available yet" });
            }

            var certificate = GetOrCreateCertificate(payload);
            var pdf = BuildCertificatePdf(certificate, BuildVerificationUrl(certificate.VerificationCode));

            try
            {
                _emailService.SendCertificateEmail(
                    application.User.Email,
                    certificate.StudentName,
                    certificate.InternshipTitle,
                    pdf,
                    $"{certificate.StudentName}-{certificate.InternshipTitle}-certificate.pdf");
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }

            return Ok(new
            {
                success = true,
                message = "Certificate emailed successfully"
            });
        }

        [Authorize(Roles = "admin")]
        [HttpGet("application/{applicationId}/download")]
        public IActionResult DownloadApplicantCertificate(int applicationId)
        {
            var application = _context.Applications
                .Include(x => x.User)
                .Include(x => x.Internship)
                .FirstOrDefault(x => x.Id == applicationId);

            if (application == null || application.User == null || application.Internship == null)
            {
                return NotFound(new { success = false, message = "Application not found" });
            }

            var payload = GetCertificatePayload(application.InternshipId, application.UserId);

            if (payload == null)
            {
                return BadRequest(new { success = false, message = "Certificate is not available yet" });
            }

            var certificate = GetOrCreateCertificate(payload);
            var pdf = BuildCertificatePdf(certificate, BuildVerificationUrl(certificate.VerificationCode));

            return File(pdf, "application/pdf", $"{payload.StudentName}-{payload.InternshipTitle}-certificate.pdf");
        }

        private CertificatePayload? GetCertificatePayload(int internshipId, int userId)
        {
            var application = _context.Applications
                .Include(x => x.User)
                .Include(x => x.Internship)
                .FirstOrDefault(x =>
                    x.UserId == userId &&
                    x.InternshipId == internshipId &&
                    x.Status == 1);

            if (application == null || application.User == null || application.Internship == null)
            {
                return null;
            }

            var result = _context.InternshipAssessmentResults
                .FirstOrDefault(x => x.UserId == userId && x.InternshipId == internshipId);

            if (result == null || result.TotalQuestions <= 0)
            {
                return null;
            }

            var minimumScore = (int)Math.Ceiling(result.TotalQuestions * 0.6);

            if (result.Score < minimumScore)
            {
                return null;
            }

            return new CertificatePayload
            {
                ApplicationId = application.Id,
                InternshipId = application.InternshipId,
                UserId = application.UserId,
                StudentName = application.User.Name,
                InternshipTitle = application.Internship.Title,
                Company = application.Internship.Company,
                Score = result.Score,
                TotalQuestions = result.TotalQuestions,
                Rank = result.Rank
            };
        }

        private Certificate GetOrCreateCertificate(CertificatePayload payload)
        {
            var certificate = _context.Certificates
                .FirstOrDefault(x => x.ApplicationId == payload.ApplicationId);

            if (certificate != null)
            {
                certificate.StudentName = payload.StudentName;
                certificate.InternshipTitle = payload.InternshipTitle;
                certificate.Company = payload.Company;
                certificate.Score = payload.Score;
                certificate.TotalQuestions = payload.TotalQuestions;
                certificate.Rank = payload.Rank;

                _context.SaveChanges();

                return certificate;
            }

            certificate = new Certificate
            {
                ApplicationId = payload.ApplicationId,
                InternshipId = payload.InternshipId,
                UserId = payload.UserId,
                StudentName = payload.StudentName,
                InternshipTitle = payload.InternshipTitle,
                Company = payload.Company,
                Score = payload.Score,
                TotalQuestions = payload.TotalQuestions,
                Rank = payload.Rank,
                VerificationCode = Guid.NewGuid().ToString(),
                IssuedAt = DateTime.UtcNow
            };

            _context.Certificates.Add(certificate);
            _context.SaveChanges();

            return certificate;
        }

        private string BuildVerificationUrl(string verificationCode)
        {
            var frontendBaseUrl = _configuration["Frontend:BaseUrl"];

            if (string.IsNullOrWhiteSpace(frontendBaseUrl))
            {
                frontendBaseUrl = "http://localhost:4200";
            }

            return $"{frontendBaseUrl.TrimEnd('/')}/verify/{verificationCode}";
        }

        private static byte[] BuildCertificatePdf(Certificate certificate, string verificationUrl)
        {
            var issuedOn = certificate.IssuedAt.ToLocalTime().ToString("dd MMM yyyy");
            var verificationCodeLine1 = certificate.VerificationCode.Length > 18
                ? certificate.VerificationCode[..18]
                : certificate.VerificationCode;
            var verificationCodeLine2 = certificate.VerificationCode.Length > 18
                ? certificate.VerificationCode[18..]
                : string.Empty;
            var qrCommands = BuildQrCodePdfCommands(verificationUrl, 414, 258, 82);
            var content = $"""
q
0.98 0.99 1 rg
0 0 612 792 re f
Q
q
1 1 1 rg
48 58 516 676 re f
Q
q
0.05 0.15 0.30 RG
3 w
62 72 488 648 re S
Q
q
0.20 0.45 0.80 RG
1.5 w
76 86 460 620 re S
Q
BT
/F2 12 Tf
0.20 0.45 0.80 rg
246 660 Td
(INTERNSHIP PORTAL) Tj
/F2 34 Tf
0.05 0.15 0.30 rg
-118 -58 Td
(Certificate of Completion) Tj
/F1 15 Tf
0.39 0.45 0.55 rg
10 -58 Td
(This certificate is proudly presented to) Tj
/F2 26 Tf
0.02 0.08 0.16 rg
0 -48 Td
({EscapePdf(certificate.StudentName)}) Tj
/F1 15 Tf
0.39 0.45 0.55 rg
-22 -44 Td
(for successfully completing the internship assessment for) Tj
/F2 20 Tf
0.05 0.15 0.30 rg
0 -42 Td
({EscapePdf(certificate.InternshipTitle)}) Tj
/F1 15 Tf
0.39 0.45 0.55 rg
0 -32 Td
(at {EscapePdf(certificate.Company)}) Tj
/F2 15 Tf
0.05 0.15 0.30 rg
-8 -70 Td
(Score: {certificate.Score}/{certificate.TotalQuestions}) Tj
150 0 Td
(Rank: {certificate.Rank}) Tj
/F1 12 Tf
0.39 0.45 0.55 rg
-150 -84 Td
(Issued on {EscapePdf(issuedOn)}) Tj
0 -28 Td
(Authorized by Internship Portal) Tj
ET
q
0.20 0.45 0.80 rg
86 170 180 2 re f
346 170 180 2 re f
Q
{qrCommands}
BT
/F2 10 Tf
0.05 0.15 0.30 rg
379 239 Td
(Verified by Internship Portal) Tj
/F1 9 Tf
0.39 0.45 0.55 rg
6 -13 Td
(Scan QR Code to Validate) Tj
/F1 7 Tf
0 -12 Td
(ID: {EscapePdf(verificationCodeLine1)}) Tj
0 -10 Td
({EscapePdf(verificationCodeLine2)}) Tj
ET
""";

            var objects = new List<string>
            {
                "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n",
                "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n",
                "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >> endobj\n",
                "4 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj\n",
                "5 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >> endobj\n",
                $"6 0 obj << /Length {System.Text.Encoding.ASCII.GetByteCount(content)} >> stream\n{content}\nendstream endobj\n"
            };

            using var stream = new MemoryStream();
            using var writer = new StreamWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);
            writer.Write("%PDF-1.4\n");

            var offsets = new List<long> { 0 };

            foreach (var obj in objects)
            {
                writer.Flush();
                offsets.Add(stream.Position);
                writer.Write(obj);
            }

            writer.Flush();
            var xref = stream.Position;
            writer.Write($"xref\n0 {objects.Count + 1}\n");
            writer.Write("0000000000 65535 f \n");

            foreach (var offset in offsets.Skip(1))
            {
                writer.Write($"{offset:0000000000} 00000 n \n");
            }

            writer.Write($"trailer << /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");
            writer.Flush();

            return stream.ToArray();
        }

        private static string BuildQrCodePdfCommands(
            string verificationUrl,
            double originX,
            double originY,
            double size)
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(verificationUrl, QRCodeGenerator.ECCLevel.Q);

            var matrix = qrData.ModuleMatrix;
            var moduleCount = matrix.Count;
            var moduleSize = size / moduleCount;
            var builder = new StringBuilder();

            builder.AppendLine("q");
            builder.AppendLine("1 1 1 rg");
            builder.AppendLine($"{PdfNumber(originX - 6)} {PdfNumber(originY - 6)} {PdfNumber(size + 12)} {PdfNumber(size + 12)} re f");
            builder.AppendLine("0.05 0.15 0.30 RG");
            builder.AppendLine("1 w");
            builder.AppendLine($"{PdfNumber(originX - 6)} {PdfNumber(originY - 6)} {PdfNumber(size + 12)} {PdfNumber(size + 12)} re S");
            builder.AppendLine("0 0 0 rg");

            for (var y = 0; y < moduleCount; y++)
            {
                for (var x = 0; x < moduleCount; x++)
                {
                    if (!matrix[y][x])
                    {
                        continue;
                    }

                    var rectX = originX + x * moduleSize;
                    var rectY = originY + (moduleCount - y - 1) * moduleSize;

                    builder.AppendLine($"{PdfNumber(rectX)} {PdfNumber(rectY)} {PdfNumber(moduleSize)} {PdfNumber(moduleSize)} re f");
                }
            }

            builder.AppendLine("Q");

            return builder.ToString();
        }

        private static string PdfNumber(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string EscapePdf(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("(", "\\(")
                .Replace(")", "\\)");
        }

        private class CertificatePayload
        {
            public int ApplicationId { get; set; }
            public int InternshipId { get; set; }
            public int UserId { get; set; }
            public string StudentName { get; set; } = string.Empty;
            public string InternshipTitle { get; set; } = string.Empty;
            public string Company { get; set; } = string.Empty;
            public int Score { get; set; }
            public int TotalQuestions { get; set; }
            public int Rank { get; set; }
        }
    }
}
