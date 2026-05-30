using backend.Data;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/verify")]
    public class VerifyController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VerifyController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("{code}")]
        public IActionResult VerifyCertificate(string code)
        {
            var certificate = _context.Certificates
                .Where(x => x.VerificationCode == code)
                .Select(x => new
                {
                    x.StudentName,
                    x.InternshipTitle,
                    x.Company,
                    x.Score,
                    x.TotalQuestions,
                    x.Rank,
                    x.VerificationCode,
                    x.IssuedAt
                })
                .FirstOrDefault();

            if (certificate == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Certificate not found"
                });
            }

            return Ok(new
            {
                success = true,
                message = "Certificate verified",
                data = certificate
            });
        }
    }
}
