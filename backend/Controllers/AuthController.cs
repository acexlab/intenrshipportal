using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using backend.Data;
using backend.Models;
using backend.DTOs;
using backend.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

        public AuthController(
            ApplicationDbContext context,
            IConfiguration configuration,
            IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }

        [HttpPost("register")]
        public IActionResult Register(RegisterDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Name, email, and password are required"
                });
            }

            var email = dto.Email.Trim();

            var existingUser = _context.Users
                .FirstOrDefault(x => x.Email == email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email already exists"
                });
            }

            var otp = Random.Shared.Next(100000, 999999).ToString();

            var pendingRegistration = _context.PendingUserRegistrations
                .FirstOrDefault(x => x.Email == email);

            if (pendingRegistration == null)
            {
                pendingRegistration = new PendingUserRegistration
                {
                    Email = email,
                    CreatedAt = DateTime.UtcNow
                };

                _context.PendingUserRegistrations.Add(pendingRegistration);
            }

            pendingRegistration.Name = dto.Name.Trim();
            pendingRegistration.Password = dto.Password;
            pendingRegistration.OtpCode = otp;
            pendingRegistration.OtpExpiresAt = DateTime.UtcNow.AddMinutes(10);

            _context.SaveChanges();

            _emailService.SendOtpEmail(pendingRegistration.Email, otp);

            return Ok(new
            {
                success = true,
                message = "Registration successful. OTP sent to email.",
                data = new
                {
                    pendingRegistration.Name,
                    pendingRegistration.Email,
                    Role = "student",
                    IsEmailVerified = false
                }
            });
        }

        [HttpPost("verify-otp")]
        public IActionResult VerifyOtp(VerifyOtpDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Otp))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email and OTP are required"
                });
            }

            var email = dto.Email.Trim();

            var existingUser = _context.Users
                .FirstOrDefault(x => x.Email == email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email is already verified"
                });
            }

            var pendingRegistration = _context.PendingUserRegistrations
                .FirstOrDefault(x => x.Email == email);

            if (pendingRegistration == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Registration not found. Please register again."
                });
            }

            if (pendingRegistration.OtpCode != dto.Otp.Trim())
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid OTP"
                });
            }

            if (pendingRegistration.OtpExpiresAt < DateTime.UtcNow)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "OTP expired"
                });
            }

            var user = new User
            {
                Name = pendingRegistration.Name,
                Email = pendingRegistration.Email,
                Password = pendingRegistration.Password,
                Role = "student",
                IsEmailVerified = true,
                OtpCode = null,
                OtpExpiresAt = null
            };

            _context.Users.Add(user);
            _context.PendingUserRegistrations.Remove(pendingRegistration);
            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Email verified successfully"
            });
        }

        [HttpPost("resend-otp")]
        public IActionResult ResendOtp(ResendOtpDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email is required"
                });
            }

            var email = dto.Email.Trim();

            var existingUser = _context.Users
                .FirstOrDefault(x => x.Email == email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email is already verified"
                });
            }

            var pendingRegistration = _context.PendingUserRegistrations
                .FirstOrDefault(x => x.Email == email);

            if (pendingRegistration == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Registration not found. Please register again."
                });
            }

            var otp = Random.Shared.Next(100000, 999999).ToString();

            pendingRegistration.OtpCode = otp;
            pendingRegistration.OtpExpiresAt = DateTime.UtcNow.AddMinutes(10);

            _context.SaveChanges();

            _emailService.SendOtpEmail(pendingRegistration.Email, otp);

            return Ok(new
            {
                success = true,
                message = "OTP resent successfully"
            });
        }

        [HttpPost("forgot-password")]
        public IActionResult ForgotPassword(ForgotPasswordDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email is required"
                });
            }

            var user = _context.Users
                .FirstOrDefault(x => x.Email == dto.Email.Trim());

            if (user == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "User not found"
                });
            }

            var otp = Random.Shared.Next(100000, 999999).ToString();

            user.OtpCode = otp;
            user.OtpExpiresAt = DateTime.UtcNow.AddMinutes(10);

            _context.SaveChanges();

            _emailService.SendPasswordResetOtpEmail(user.Email, otp);

            return Ok(new
            {
                success = true,
                message = "Password reset OTP sent to your email"
            });
        }

        [HttpPost("reset-password")]
        public IActionResult ResetPassword(ResetPasswordDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Otp) ||
                string.IsNullOrWhiteSpace(dto.NewPassword))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Email, OTP, and new password are required"
                });
            }

            if (dto.NewPassword.Length < 6)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Password must be at least 6 characters"
                });
            }

            var user = _context.Users
                .FirstOrDefault(x => x.Email == dto.Email.Trim());

            if (user == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "User not found"
                });
            }

            if (user.OtpCode != dto.Otp.Trim())
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid OTP"
                });
            }

            if (user.OtpExpiresAt == null || user.OtpExpiresAt < DateTime.UtcNow)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "OTP expired"
                });
            }

            user.Password = dto.NewPassword;
            user.OtpCode = null;
            user.OtpExpiresAt = null;

            _context.SaveChanges();

            return Ok(new
            {
                success = true,
                message = "Password updated successfully. You can now log in."
            });
        }

        [HttpPost("login")]
        public IActionResult Login(LoginDto dto)
        {
            var user = _context.Users
                .FirstOrDefault(x =>
                    x.Email == dto.Email &&
                    x.Password == dto.Password);

            if (user == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid email or password"
                });
            }

            if (user.Role == "student" && !user.IsEmailVerified)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Please verify your email before login"
                });
            }

            return Ok(new
            {
                success = true,
                message = "Login successful",
                data = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.Role,
                    token = GenerateJwtToken(user)
                }
            });
        }

        private string GenerateJwtToken(User user)
        {
            var secret = _configuration["Jwt:Secret"];

            if (string.IsNullOrWhiteSpace(secret))
            {
                secret = _configuration["Jwt:Key"];
            }

            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException("JWT secret/key is not configured.");
            }

            var expirationMinutes = _configuration.GetValue<int?>("Jwt:ExpirationMinutes") ?? 60;

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
