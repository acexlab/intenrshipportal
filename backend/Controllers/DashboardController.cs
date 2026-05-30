using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using backend.Data;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin,superadmin")]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("stats")]
        public IActionResult GetDashboardStats()
        {
            var totalUsers = _context.Users.Count();

            var totalStudents = _context.Users
                .Count(x => x.Role == "student");

            var totalAdmins = _context.Users
                .Count(x => x.Role == "admin");

            var totalInternships = _context.Internships.Count();

            var openInternships = _context.Internships
                .Count(x => x.Status == 1);

            var closedInternships = _context.Internships
                .Count(x => x.Status == 0);

            var totalApplications = _context.Applications.Count();

            var acceptedApplications = _context.Applications
                .Count(x => x.Status == 1);

            var rejectedApplications = _context.Applications
                .Count(x => x.Status == 2);

            var pendingApplications = _context.Applications
                .Count(x => x.Status == 0);

            return Ok(new
            {
                success = true,
                message = "Dashboard data fetched successfully",
                data = new
                {
                    totalUsers,
                    totalStudents,
                    totalAdmins,
                    totalInternships,
                    openInternships,
                    closedInternships,
                    totalApplications,
                    acceptedApplications,
                    rejectedApplications,
                    pendingApplications
                }
            });
        }

        [HttpGet("recent-applications")]
        public IActionResult GetRecentApplications()
        {
            var recentApplications = _context.Applications
                .Include(x => x.User)
                .Include(x => x.Internship)
                .OrderByDescending(x => x.AppliedAt)
                .Take(10)
                .Select(x => new
                {
                    applicationId = x.Id,
                    studentName = x.User != null ? x.User.Name : string.Empty,
                    internshipTitle = x.Internship != null ? x.Internship.Title : string.Empty,
                    appliedAt = x.AppliedAt,
                    status = x.Status
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Recent applications fetched successfully",
                data = recentApplications
            });
        }

        [HttpGet("recent-internships")]
        public IActionResult GetRecentInternships()
        {
            var recentInternships = _context.Internships
                .OrderByDescending(x => x.CreatedAt)
                .Take(10)
                .Select(x => new
                {
                    x.Id,
                    x.Title,
                    x.Company,
                    x.Location,
                    x.TechStack,
                    x.MaxApplications,
                    x.CreatedAt,
                    x.Status,
                    x.IsFeedbackEnabled
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Recent internships fetched successfully",
                data = recentInternships
            });
        }

        [HttpGet("application-analytics")]
        public IActionResult GetApplicationAnalytics()
        {
            var analytics = new
            {
                pending = _context.Applications.Count(x => x.Status == 0),
                accepted = _context.Applications.Count(x => x.Status == 1),
                rejected = _context.Applications.Count(x => x.Status == 2)
            };

            return Ok(new
            {
                success = true,
                message = "Application analytics fetched successfully",
                data = analytics
            });
        }

        [HttpGet("internship-analytics")]
        public IActionResult GetInternshipAnalytics()
        {
            var internshipAnalytics = _context.Internships
                .Select(x => new
                {
                    internshipId = x.Id,
                    internshipTitle = x.Title,
                    totalApplications = _context.Applications
                        .Count(a => a.InternshipId == x.Id)
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Internship analytics fetched successfully",
                data = internshipAnalytics
            });
        }
    }
}