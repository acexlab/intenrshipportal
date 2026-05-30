namespace backend.Models
{
    public class InternshipQuestion
    {
        public int Id { get; set; }

        public int InternshipId { get; set; }

        public string QuestionText { get; set; } = string.Empty;

        public string OptionA { get; set; } = string.Empty;

        public string OptionB { get; set; } = string.Empty;

        public string OptionC { get; set; } = string.Empty;

        public string OptionD { get; set; } = string.Empty;

        public string CorrectOption { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonIgnore]
        public Internship? Internship { get; set; }
    }
}
