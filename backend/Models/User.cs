namespace backend.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }

        public bool IsEmailVerified { get; set; }
        public string? OtpCode { get; set; }
        public DateTime? OtpExpiresAt { get; set; }

        public string Department { get; set; } = string.Empty;
        public int Year { get; set; }
        public decimal Cgpa { get; set; }
        public string Skills { get; set; } = string.Empty;
    }
}