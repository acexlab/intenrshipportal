using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Models;
using backend.DTOs;
using backend.Extensions;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FeedbackController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public FeedbackController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "student")]
        [HttpPost]
        public IActionResult CreateFeedback(CreateFeedbackDto dto)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var internship = _context.Internships.Find(dto.InternshipId);

            if (internship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Internship not found"
                });
            }

            if (!internship.IsFeedbackEnabled)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Feedback is not enabled for this internship"
                });
            }

            var isSelected = _context.Applications.Any(x =>
                x.UserId == userId &&
                x.InternshipId == dto.InternshipId &&
                x.Status == 1);

            if (!isSelected)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Only selected students can submit feedback"
                });
            }

            var alreadySubmitted = _context.Feedbacks.Any(x =>
                x.UserId == userId &&
                x.InternshipId == dto.InternshipId);

            if (alreadySubmitted)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "You have already submitted feedback for this internship"
                });
            }

            var feedback = new Feedback
            {
                InternshipId = dto.InternshipId,
                UserId = userId,
                Message = dto.Message,
                Rating = dto.Rating,
                CreatedAt = DateTime.Now
            };

            _context.Feedbacks.Add(feedback);
            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Feedback submitted successfully",
                data = feedback
            });
        }

        [Authorize(Roles = "admin")]
        [HttpGet]
        public IActionResult GetAllFeedbacks()
        {
            var feedbacks = _context.Feedbacks
                .Include(x => x.User)
                .Include(x => x.Internship)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new
                {
                    x.Id,
                    x.InternshipId,
                    internshipTitle = x.Internship != null ? x.Internship.Title : string.Empty,
                    x.UserId,
                    studentName = x.User != null ? x.User.Name : string.Empty,
                    studentEmail = x.User != null ? x.User.Email : string.Empty,
                    x.Message,
                    x.Rating,
                    x.CreatedAt
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Feedback fetched successfully",
                data = feedbacks
            });
        }

        [Authorize(Roles = "admin")]
        [HttpGet("internship/{internshipId}")]
        public IActionResult GetFeedbacks(int internshipId)
        {
            var feedbacks = _context.Feedbacks
                .Include(x => x.User)
                .Include(x => x.Internship)
                .Where(x => x.InternshipId == internshipId)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new
                {
                    x.Id,
                    x.InternshipId,
                    internshipTitle = x.Internship != null ? x.Internship.Title : string.Empty,
                    x.UserId,
                    studentName = x.User != null ? x.User.Name : string.Empty,
                    studentEmail = x.User != null ? x.User.Email : string.Empty,
                    x.Message,
                    x.Rating,
                    x.CreatedAt
                })
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Feedback fetched successfully",
                data = feedbacks
            });
        }
    }
}
