namespace backend.Models
{
    public class Certificate
    {
        public int Id { get; set; }

        public int ApplicationId { get; set; }

        public int InternshipId { get; set; }

        public int UserId { get; set; }

        public string StudentName { get; set; } = string.Empty;

        public string InternshipTitle { get; set; } = string.Empty;

        public string Company { get; set; } = string.Empty;

        public int Score { get; set; }

        public int TotalQuestions { get; set; }

        public int Rank { get; set; }

        public string VerificationCode { get; set; } = string.Empty;

        public DateTime IssuedAt { get; set; }

        public Application? Application { get; set; }

        public Internship? Internship { get; set; }

        public User? User { get; set; }
    }
}
