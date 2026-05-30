using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Models;
using backend.DTOs;
using backend.Extensions;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InternshipController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public InternshipController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet]
        public IActionResult GetInternships()
        {
            var internships = _context.Internships
                .Where(x => x.Status == 1)
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            if (User.Identity != null &&
                User.Identity.IsAuthenticated &&
                User.IsInRole("student") &&
                User.TryGetUserId(out var userId))
            {
                var student = _context.Users.Find(userId);

                if (student == null)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Invalid token"
                    });
                }

                internships = internships
                    .Where(x => IsEligible(student, x))
                    .ToList();
            }

            return Ok(new
            {
                success = true,
                message = "Internships fetched successfully",
                data = internships
            });
        }

        [HttpGet("{id}")]
        public IActionResult GetInternship(int id)
        {
            var internship = _context.Internships
                .FirstOrDefault(x => x.Id == id && x.Status == 1);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            if (User.Identity != null &&
                User.Identity.IsAuthenticated &&
                User.IsInRole("student") &&
                User.TryGetUserId(out var userId))
            {
                var student = _context.Users.Find(userId);

                if (student == null || !IsEligible(student, internship))
                {
                    return Forbid();
                }
            }

            return Ok(new
            {
                success = true,
                message = "Internship fetched successfully",
                data = internship
            });
        }

        [Authorize(Roles = "admin")]
        [HttpPost]
        public IActionResult CreateInternship(CreateInternshipDto dto)
        {
            if (!User.TryGetUserId(out var adminId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            if (dto.AssessmentQuestionCount > (dto.Questions?.Count ?? 0))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Assessment question count cannot exceed the number of questions added"
                });
            }

            var internship = new Internship
            {
                Title = dto.Title,
                Description = dto.Description,
                TechStack = dto.TechStack,
                Company = dto.Company,
                Location = dto.Location,
                MaxApplications = dto.MaxApplications,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Updates = dto.Updates,
                AssessmentQuestionCount = dto.AssessmentQuestionCount,
                RequiredDepartment = dto.RequiredDepartment,
                MinimumYear = dto.MinimumYear,
                MinimumCgpa = dto.MinimumCgpa,
                RequiredSkills = dto.RequiredSkills,
                CreatorId = adminId,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Status = 1,
                IsFeedbackEnabled = false,
                IsAssessmentEnabled = dto.IsAssessmentEnabled
            };

            foreach (var question in BuildQuestions(dto.Questions, internship))
            {
                internship.Questions.Add(question);
            }

            _context.Internships.Add(internship);
            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Internship created successfully",
                data = internship
            });
        }

        [Authorize(Roles = "admin")]
        [HttpPut("{id}")]
        public IActionResult UpdateInternship(int id, UpdateInternshipDto dto)
        {
            if (dto.AssessmentQuestionCount > (dto.Questions?.Count ?? 0))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Assessment question count cannot exceed the number of questions added"
                });
            }

            var internship = _context.Internships
                .Include(x => x.Questions)
                .FirstOrDefault(x => x.Id == id);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            internship.Title = dto.Title;
            internship.Description = dto.Description;
            internship.TechStack = dto.TechStack;
            internship.Company = dto.Company;
            internship.Location = dto.Location;
            internship.MaxApplications = dto.MaxApplications;
            internship.StartDate = dto.StartDate;
            internship.EndDate = dto.EndDate;
            internship.Updates = dto.Updates;
            internship.AssessmentQuestionCount = dto.AssessmentQuestionCount;
            internship.RequiredDepartment = dto.RequiredDepartment;
            internship.MinimumYear = dto.MinimumYear;
            internship.MinimumCgpa = dto.MinimumCgpa;
            internship.RequiredSkills = dto.RequiredSkills;
            internship.Status = dto.Status;
            internship.IsFeedbackEnabled = dto.IsFeedbackEnabled;
            internship.IsAssessmentEnabled = dto.IsAssessmentEnabled;
            internship.UpdatedAt = DateTime.Now;

            _context.InternshipQuestions.RemoveRange(internship.Questions);

            foreach (var question in BuildQuestions(dto.Questions, internship))
            {
                internship.Questions.Add(question);
            }

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Internship updated successfully",
                data = internship
            });
        }

        [Authorize(Roles = "admin")]
        [HttpPost("{id}/poster")]
        [RequestSizeLimit(10485760)]
        [RequestFormLimits(MultipartBodyLengthLimit = 10485760)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadPoster(int id, [FromForm] UploadInternshipPosterDto request)
        {
            var internship = _context.Internships.Find(id);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            var file = request.File;

            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "No poster uploaded"
                });
            }

            var ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if (!allowedExtensions.Contains(ext))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Only JPG, PNG, and WEBP poster images are allowed"
                });
            }

            var webRootPath = _env.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRootPath))
            {
                webRootPath = Path.Combine(_env.ContentRootPath, "wwwroot");
            }

            var uploadRoot = Path.Combine(webRootPath, "uploads", "internship-posters", id.ToString());

            if (!Directory.Exists(uploadRoot))
            {
                Directory.CreateDirectory(uploadRoot);
            }

            var originalFileName = Path.GetFileName(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadRoot, uniqueFileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            internship.PosterFileName = originalFileName;
            internship.PosterFilePath = $"/uploads/internship-posters/{id}/{uniqueFileName}";
            internship.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Poster uploaded successfully",
                data = new
                {
                    internship.Id,
                    internship.PosterFileName,
                    internship.PosterFilePath,
                    posterUrl = BuildPublicUrl(internship.PosterFilePath)
                }
            });
        }

        [Authorize(Roles = "admin")]
        [HttpGet("admin/{id}")]
        public IActionResult GetAdminInternship(int id)
        {
            var internship = _context.Internships
                .Include(x => x.Questions)
                .FirstOrDefault(x => x.Id == id);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            return Ok(new
            {
                success = true,
                message = "Internship fetched successfully",
                data = internship
            });
        }

        [Authorize(Roles = "admin")]
        [HttpPut("{id}/assessment")]
        public IActionResult ToggleAssessment(int id)
        {
            var internship = _context.Internships
                .Include(x => x.Questions)
                .FirstOrDefault(x => x.Id == id);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            if (!internship.IsAssessmentEnabled &&
                (internship.AssessmentQuestionCount <= 0 ||
                 internship.Questions.Count < internship.AssessmentQuestionCount))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Add enough questions and set assessment question count before enabling assessment"
                });
            }

            internship.IsAssessmentEnabled = !internship.IsAssessmentEnabled;
            internship.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = internship.IsAssessmentEnabled
                    ? "Assessment enabled"
                    : "Assessment disabled",
                data = internship
            });
        }

        [Authorize(Roles = "admin")]
        [HttpPut("{id}/feedback")]
        public IActionResult ToggleFeedback(int id)
        {
            var internship = _context.Internships.Find(id);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            internship.IsFeedbackEnabled = !internship.IsFeedbackEnabled;
            internship.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = internship.IsFeedbackEnabled
                    ? "Feedback enabled"
                    : "Feedback disabled",
                data = internship
            });
        }

        [Authorize(Roles = "admin")]
        [HttpDelete("{id}")]
        public IActionResult DeleteInternship(int id)
        {
            var internship = _context.Internships.Find(id);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            internship.Status = 0;
            internship.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Internship deleted successfully"
            });
        }

        private static bool IsEligible(User student, Internship internship)
        {
            if (!string.IsNullOrWhiteSpace(internship.RequiredDepartment) &&
                !string.Equals(student.Department, internship.RequiredDepartment, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (student.Year < internship.MinimumYear)
            {
                return false;
            }

            if (student.Cgpa < internship.MinimumCgpa)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(internship.RequiredSkills))
            {
                var requiredSkills = internship.RequiredSkills
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                var studentSkills = student.Skills
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                foreach (var requiredSkill in requiredSkills)
                {
                    var hasSkill = studentSkills.Any(skill =>
                        string.Equals(skill, requiredSkill, StringComparison.OrdinalIgnoreCase));

                    if (!hasSkill)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
        [Authorize(Roles = "admin")]
[HttpGet("admin")]
public IActionResult GetAdminInternships(int pageNumber = 1, int pageSize = 5)
{
    var query = _context.Internships
        .Include(x => x.Questions)
        .OrderByDescending(x => x.CreatedAt);

    var totalCount = query.Count();

    var internships = query
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .ToList();

    return Ok(new
    {
        success = true,
        message = "Internships fetched successfully",
        data = new
        {
            items = internships,
            totalCount,
            pageNumber,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        }
    });
}

        private string BuildPublicUrl(string storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath))
            {
                return string.Empty;
            }

            return storedPath.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? storedPath
                : $"{Request.Scheme}://{Request.Host}{storedPath}";
        }

        private static List<InternshipQuestion> BuildQuestions(
            IEnumerable<InternshipQuestionDto>? questionDtos,
            Internship internship)
        {
            return (questionDtos ?? Enumerable.Empty<InternshipQuestionDto>())
                .Where(x => !string.IsNullOrWhiteSpace(x.QuestionText))
                .Select(x => new InternshipQuestion
                {
                    QuestionText = x.QuestionText.Trim(),
                    OptionA = x.OptionA.Trim(),
                    OptionB = x.OptionB.Trim(),
                    OptionC = x.OptionC.Trim(),
                    OptionD = x.OptionD.Trim(),
                    CorrectOption = x.CorrectOption.Trim().ToUpperInvariant()
                })
                .ToList();
        }
    }
}
