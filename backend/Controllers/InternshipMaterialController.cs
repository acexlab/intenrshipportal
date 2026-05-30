using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using backend.Data;
using backend.DTOs;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/Internship/{internshipId}/materials")]
    public class InternshipMaterialController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<InternshipMaterialController> _logger;

        public InternshipMaterialController(ApplicationDbContext context, IWebHostEnvironment env, ILogger<InternshipMaterialController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        private string BuildPublicUrl(int internshipId, string storedPath)
        {
            var relativePath = storedPath;

            if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith('/'))
            {
                var fileName = Path.GetFileName(storedPath ?? string.Empty);
                relativePath = $"/uploads/internship-materials/{internshipId}/{fileName}";
            }

            return $"{Request.Scheme}://{Request.Host}{relativePath}";
        }

        [HttpGet]
        [Authorize]
        public IActionResult GetMaterials(int internshipId)
        {
            var materials = _context.InternshipMaterials
                .Where(m => m.InternshipId == internshipId)
                .ToList();

            var items = materials
                .Select(m => new {
                    m.Id,
                    m.FileName,
                    Url = BuildPublicUrl(internshipId, m.FilePath),
                    m.UploadedAt
                })
                .ToList();

            _logger.LogInformation("Materials fetched for Internship {InternshipId}, count {Count}", internshipId, items.Count);

            return Ok(new { success = true, message = "Materials fetched.", data = items });
        }

        [HttpPost]
        [Authorize(Roles = "admin,superadmin")]
        [RequestSizeLimit(52428800)] // 50 MB
        [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadMaterial(int internshipId, [FromForm] UploadInternshipMaterialDto request)
        {
            var file = request?.File;

            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("Upload attempt with no file for internship {InternshipId}", internshipId);
                return BadRequest(new { success = false, message = "No file uploaded." });
            }

            // Accept only PDF files
            var allowedContentType = "application/pdf";
            var ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();

            if (!string.Equals(file.ContentType, allowedContentType, StringComparison.OrdinalIgnoreCase) && ext != ".pdf")
            {
                _logger.LogWarning("Rejected upload for internship {InternshipId}: invalid content-type {ContentType} and ext {Ext}", internshipId, file.ContentType, ext);
                return BadRequest(new { success = false, message = "Only PDF files are allowed." });
            }

            var webRootPath = _env.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(_env.ContentRootPath, "wwwroot");
            }

            var uploadsRoot = Path.Combine(webRootPath, "uploads", "internship-materials", internshipId.ToString());

            if (!Directory.Exists(uploadsRoot))
            {
                Directory.CreateDirectory(uploadsRoot);
            }

            var originalFileName = Path.GetFileName(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsRoot, uniqueFileName);

            try
            {
                // Log incoming upload details
                var userName = User?.Identity?.Name ?? User?.FindFirst(ClaimTypes.Name)?.Value ?? "anonymous";
                _logger.LogInformation("Upload request by {User} for Internship {InternshipId}: filename={FileName}, size={Size}, contentType={ContentType}", userName, internshipId, originalFileName, file.Length, file.ContentType);

                await using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream);

                var material = new InternshipMaterial
                {
                    InternshipId = internshipId,
                    FileName = originalFileName,
                    FilePath = $"/uploads/internship-materials/{internshipId}/{uniqueFileName}",
                    UploadedAt = DateTime.UtcNow
                };

                _context.InternshipMaterials.Add(material);
                await _context.SaveChangesAsync();

                var url = BuildPublicUrl(internshipId, material.FilePath);

                _logger.LogInformation("Upload saved: Internship {InternshipId} material id={MaterialId} path={Path}", internshipId, material.Id, material.FilePath);

                return Ok(new { success = true, message = "File uploaded.", data = new { material.Id, material.FileName, Url = url } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save uploaded file for internship {InternshipId}", internshipId);
                return StatusCode(500, new { success = false, message = "Failed to save file.", detail = ex.Message });
            }
        }
    }
}
