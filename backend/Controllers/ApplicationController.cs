using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Models;
using backend.DTOs;
using backend.Extensions;
using backend.Services;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ApplicationController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public ApplicationController(
            ApplicationDbContext context,
            IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        [Authorize(Roles = "student")]
        [HttpPost("apply")]
        public IActionResult Apply(ApplyInternshipDto dto)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var student = _context.Users.Find(userId);

            if (student == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Student not found"
                });
            }

            var internship = _context.Internships
                .FirstOrDefault(x => x.Id == dto.InternshipId && x.Status == 1);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found or closed"
                });
            }

            if (!IsEligible(student, internship))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "You are not eligible for this internship"
                });
            }

            var alreadyApplied = _context.Applications
                .Any(x => x.InternshipId == dto.InternshipId && x.UserId == userId);

            if (alreadyApplied)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "You have already applied for this internship"
                });
            }

            var totalApplications = _context.Applications
                .Count(x => x.InternshipId == dto.InternshipId);

            if (totalApplications >= internship.MaxApplications)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Maximum applications reached"
                });
            }

            var application = new Application
            {
                InternshipId = dto.InternshipId,
                UserId = userId,
                AppliedAt = DateTime.Now,
                Status = 0
            };

            _context.Applications.Add(application);
            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Application submitted successfully",
                data = application
            });
        }

        [Authorize(Roles = "student")]
        [HttpPut("{id}")]
        public IActionResult UpdateApplication(int id, ApplyInternshipDto dto)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var student = _context.Users.Find(userId);

            if (student == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Student not found"
                });
            }

            var application = _context.Applications
                .FirstOrDefault(x => x.Id == id && x.UserId == userId);

            if (application == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Application not found"
                });
            }

            var internship = _context.Internships
                .FirstOrDefault(x => x.Id == dto.InternshipId && x.Status == 1);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found or closed"
                });
            }

            if (!IsEligible(student, internship))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "You are not eligible for this internship"
                });
            }

            application.InternshipId = dto.InternshipId;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Application updated successfully",
                data = application
            });
        }

        [Authorize(Roles = "admin")]
        [HttpPut("status/{id}")]
        public IActionResult UpdateApplicationStatus(int id, UpdateApplicationStatusDto dto)
        {
            var application = _context.Applications
                .Include(x => x.User)
                .Include(x => x.Internship)
                .FirstOrDefault(x => x.Id == id);

            if (application == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Application not found"
                });
            }

            application.Status = dto.Status;

            var statusText = dto.Status switch
            {
                1 => "selected",
                2 => "rejected",
                _ => "updated"
            };

            var internshipTitle = application.Internship?.Title ?? "the internship";

            var notification = new Notification
            {
                UserId = application.UserId,
                Title = "Application Status Updated",
                Message = $"Your application for {internshipTitle} has been {statusText}.",
                NotificationType = "application",
                IsGlobal = false,
                IsRead = false,
                CreatedAt = DateTime.Now
            };

            _context.Notifications.Add(notification);

            if (dto.Status == 1 &&
                application.User != null &&
                application.Internship != null)
            {
                _emailService.SendApplicationSelectedEmail(
                    application.User.Email,
                    application.User.Name,
                    application.Internship.Title,
                    application.Internship.Company,
                    application.Internship.Location,
                    application.Internship.StartDate,
                    application.Internship.EndDate);
            }

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Application status updated successfully",
                data = new
                {
                    application,
                    notification
                }
            });
        }

        [Authorize(Roles = "admin")]
        [HttpGet("internship/{internshipId}")]
        public IActionResult GetApplicationsByInternship(int internshipId)
        {
            var applications = _context.Applications
                .Include(x => x.User)
                .Include(x => x.Internship)
                .Where(x => x.InternshipId == internshipId)
                .OrderByDescending(x => x.AppliedAt)
                .Select(x => new
                {
                    x.Id,
                    x.InternshipId,
                    x.UserId,
                    internshipTitle = x.Internship != null ? x.Internship.Title : string.Empty,
                    studentName = x.User != null ? x.User.Name : string.Empty,
                    studentEmail = x.User != null ? x.User.Email : string.Empty,
                    studentDepartment = x.User != null ? x.User.Department : string.Empty,
                    studentYear = x.User != null ? x.User.Year : 0,
                    studentCgpa = x.User != null ? x.User.Cgpa : 0,
                    studentSkills = x.User != null ? x.User.Skills : string.Empty,
                    assessmentScore = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.InternshipId && r.UserId == x.UserId)
                        .Select(r => (int?)r.Score)
                        .FirstOrDefault(),
                    assessmentTotalQuestions = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.InternshipId && r.UserId == x.UserId)
                        .Select(r => (int?)r.TotalQuestions)
                        .FirstOrDefault(),
                    assessmentRank = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.InternshipId && r.UserId == x.UserId)
                        .Select(r => (int?)r.Rank)
                        .FirstOrDefault(),
                    assessmentGrade = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.InternshipId && r.UserId == x.UserId)
                        .Select(r => r.TotalQuestions > 0
                            ? r.Score * 100m / r.TotalQuestions >= 90 ? "Outstanding"
                            : r.Score * 100m / r.TotalQuestions >= 75 ? "Excellent"
                            : r.Score * 100m / r.TotalQuestions >= 60 ? "Passed"
                            : "Failed"
                            : "Failed")
                        .FirstOrDefault(),
                    assessmentSubmittedAt = _context.InternshipAssessmentResults
                        .Where(r => r.InternshipId == x.InternshipId && r.UserId == x.UserId)
                        .Select(r => (DateTime?)r.SubmittedAt)
                        .FirstOrDefault(),
                    x.Status,
                    x.AppliedAt
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Applications fetched successfully",
                data = applications
            });
        }

        [Authorize(Roles = "admin")]
        [HttpGet]
        public IActionResult GetApplications()
        {
            var applications = _context.Applications
                .Include(x => x.User)
                .Include(x => x.Internship)
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Applications fetched successfully",
                data = applications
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
    }
}
