using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.DTOs;
using backend.Models;
using backend.Extensions;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "student")]
    public class StudentDashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StudentDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // STUDENT STATS

        [HttpGet("stats")]
        public IActionResult GetStudentStats()
        {
            if(!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var totalApplied = _context.Applications
                .Count(x => x.UserId == userId);

            var accepted = _context.Applications
                .Count(x =>
                    x.UserId == userId &&
                    x.Status == 1);

            var rejected = _context.Applications
                .Count(x =>
                    x.UserId == userId &&
                    x.Status == 2);

            var pending = _context.Applications
                .Count(x =>
                    x.UserId == userId &&
                    x.Status == 0);

            return Ok(new
            {
                success = true,

                message = "Student dashboard fetched successfully",

                data = new
                {
                    totalApplied,
                    accepted,
                    rejected,
                    pending
                }
            });
        }

        // APPLICATION HISTORY

        [HttpGet("applications")]
        public IActionResult GetMyApplications()
        {
            if(!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var applications = _context.Applications
                .Include(x => x.Internship)
                .Where(x => x.UserId == userId)
                .GroupJoin(
                    _context.Feedbacks.Where(f => f.UserId == userId),
                    application => application.InternshipId,
                    feedback => feedback.InternshipId,
                    (application, feedbacks) => new
                    {
                        Application = application,
                        HasSubmittedFeedback = feedbacks.Any()
                    })
                .Select(x => new
                {
                    x.Application.Id,

                    internshipId = x.Application.InternshipId,

                    internshipTitle = x.Application.Internship.Title,

                    internshipDescription = x.Application.Internship.Description,

                    company = x.Application.Internship.Company,

                    location = x.Application.Internship.Location,

                    isFeedbackEnabled = x.Application.Internship.IsFeedbackEnabled,

                    isAssessmentEnabled = x.Application.Internship.IsAssessmentEnabled,

                    hasSubmittedFeedback = x.HasSubmittedFeedback,

                    assessmentScore = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.Application.InternshipId && r.UserId == userId)
                        .Select(r => (int?)r.Score)
                        .FirstOrDefault(),

                    assessmentTotalQuestions = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.Application.InternshipId && r.UserId == userId)
                        .Select(r => (int?)r.TotalQuestions)
                        .FirstOrDefault(),

                    assessmentRank = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.Application.InternshipId && r.UserId == userId)
                        .Select(r => (int?)r.Rank)
                        .FirstOrDefault(),

                    assessmentGrade = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.Application.InternshipId && r.UserId == userId)
                        .Select(r => r.TotalQuestions > 0
                            ? r.Score * 100m / r.TotalQuestions >= 90 ? "Outstanding"
                            : r.Score * 100m / r.TotalQuestions >= 75 ? "Excellent"
                            : r.Score * 100m / r.TotalQuestions >= 60 ? "Passed"
                            : "Failed"
                            : "Failed")
                        .FirstOrDefault(),

                    assessmentSubmittedAt = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.Application.InternshipId && r.UserId == userId)
                        .Select(r => (DateTime?)r.SubmittedAt)
                        .FirstOrDefault(),

                    x.Application.AppliedAt,

                    x.Application.Status
                })
                .ToList();

            return Ok(new
            {
                success = true,

                message = "Applications fetched successfully",

                data = applications
            });
        }

        [HttpGet("selected-materials")]
        public IActionResult GetSelectedInternshipMaterials()
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var selectedApplication = _context.Applications
                .Include(x => x.Internship)
                .Where(x => x.UserId == userId && x.Status == 1)
                .OrderByDescending(x => x.AppliedAt)
                .FirstOrDefault();

            if (selectedApplication == null)
            {
                return Ok(new
                {
                    success = true,
                    message = "No selected internship found",
                    data = new
                    {
                        internship = (object?)null,
                        materials = Array.Empty<object>()
                    }
                });
            }

            string BuildPublicUrl(string storedPath)
            {
                var relativePath = storedPath;

                if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith('/'))
                {
                    var fileName = System.IO.Path.GetFileName(storedPath ?? string.Empty);
                    relativePath = $"/uploads/internship-materials/{selectedApplication.InternshipId}/{fileName}";
                }

                return $"{Request.Scheme}://{Request.Host}{relativePath}";
            }

            var materials = _context.InternshipMaterials
                .Where(x => x.InternshipId == selectedApplication.InternshipId)
                .ToList()
                .Select(x => new
                {
                    x.Id,
                    x.FileName,
                    Url = BuildPublicUrl(x.FilePath),
                    x.UploadedAt
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Selected internship materials fetched",
                data = new
                {
                    internship = new
                    {
                        id = selectedApplication.InternshipId,
                        title = selectedApplication.Internship.Title
                    },
                    materials
                }
            });
        }

        // NOTIFICATIONS

        [HttpGet("notifications")]
        public IActionResult GetNotifications()
        {
            if(!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var notifications = _context.Notifications
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            return Ok(new
            {
                success = true,

                message = "Notifications fetched successfully",

                data = notifications
            });
        }

        [HttpGet("profile")]
        public IActionResult GetProfile()
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var user = _context.Users.Find(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Profile not found"
                });
            }

            return Ok(new
            {
                success = true,
                message = "Profile fetched successfully",
                data = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.Role,
                    user.Department,
                    user.Year,
                    user.Cgpa,
                    user.Skills,
                    user.IsEmailVerified
                }
            });
        }

        [HttpPut("profile")]
        public IActionResult UpdateProfile(UpdateStudentProfileDto dto)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var user = _context.Users.Find(userId);

            if (user == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Profile not found"
                });
            }

            if (string.IsNullOrWhiteSpace(dto.Name) ||
                string.IsNullOrWhiteSpace(dto.Department) ||
                string.IsNullOrWhiteSpace(dto.Skills))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Please fill all required fields"
                });
            }

            if (dto.Year < 1 || dto.Year > 5)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Year must be between 1 and 5"
                });
            }

            if (dto.Cgpa < 0 || dto.Cgpa > 10)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "CGPA must be between 0 and 10"
                });
            }

            user.Name = dto.Name.Trim();
            user.Department = dto.Department.Trim();
            user.Year = dto.Year;
            user.Cgpa = dto.Cgpa;
            user.Skills = dto.Skills.Trim();

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Profile updated successfully",
                data = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.Role,
                    user.Department,
                    user.Year,
                    user.Cgpa,
                    user.Skills,
                    user.IsEmailVerified
                }
            });
        }
    }
}
