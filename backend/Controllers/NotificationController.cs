using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using backend.Data;
using backend.Extensions;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public NotificationController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult GetNotifications()
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var notifications = _context.Notifications
                .Where(x => x.IsGlobal || x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            return Ok(new
            {
                success = true,
                message = "Notifications fetched successfully",
                data = notifications
            });
        }

        [HttpPut("read/{id}")]
        public IActionResult MarkAsRead(int id)
        {
            if (!User.TryGetUserId(out var userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid token"
                });
            }

            var notification = _context.Notifications
                .FirstOrDefault(x =>
                    x.Id == id &&
                    (x.IsGlobal || x.UserId == userId));

            if (notification == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Notification not found"
                });
            }

            notification.IsRead = true;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Notification marked as read"
            });
        }
    }
}