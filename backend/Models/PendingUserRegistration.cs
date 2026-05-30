namespace backend.Models
{
    public class PendingUserRegistration
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string OtpCode { get; set; } = string.Empty;
        public DateTime OtpExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
