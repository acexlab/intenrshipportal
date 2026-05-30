using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using backend.Data;
using backend.DTOs;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "superadmin")]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("users")]
        public IActionResult GetUsers()
        {
            var users = _context.Users.ToList();

            return Ok(new
            {
                success = true,
                message = "Users fetched successfully",
                data = users
            });
        }

        [HttpPut("role/{id}")]
        public IActionResult UpdateRole(int id, UpdateRoleDto dto)
        {
            var user = _context.Users.Find(id);

            if (user == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "User not found"
                });
            }

            user.Role = dto.Role;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "User role updated successfully",
                data = user
            });
        }
        [HttpDelete("users/{id}")]
public IActionResult DeleteUser(int id)
{
    var user = _context.Users.Find(id);

    if (user == null)
    {
        return NotFound(new
        {
            success = false,
            message = "User not found"
        });
    }

    _context.Users.Remove(user);
    _context.SaveChanges();

    return Ok(new
    {
        success = true,
        message = "User deleted successfully"
    });
}
    }
}