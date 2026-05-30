namespace backend.Models
{
    public class Feedback
    {
        public int Id { get; set; }
        public int InternshipId { get; set; }
        public int UserId { get; set; }
        public string Message { get; set; } = string.Empty;
        public int Rating { get; set; }
        public DateTime CreatedAt { get; set; }

        public Internship? Internship { get; set; }
        public User? User { get; set; }
    }
}