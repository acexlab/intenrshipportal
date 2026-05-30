namespace backend.Models
{
    public class InternshipAssessmentResult
    {
        public int Id { get; set; }

        public int InternshipId { get; set; }

        public int UserId { get; set; }

        public int Score { get; set; }

        public int TotalQuestions { get; set; }

        public int Rank { get; set; }

        public DateTime SubmittedAt { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public Internship? Internship { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public User? User { get; set; }
    }
}
