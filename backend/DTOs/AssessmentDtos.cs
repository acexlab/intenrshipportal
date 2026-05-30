namespace backend.DTOs
{
    public class AssessmentQuestionResponseDto
    {
        public int Id { get; set; }

        public string QuestionText { get; set; } = string.Empty;

        public string OptionA { get; set; } = string.Empty;

        public string OptionB { get; set; } = string.Empty;

        public string OptionC { get; set; } = string.Empty;

        public string OptionD { get; set; } = string.Empty;
    }

    public class SubmitAssessmentAnswerDto
    {
        public int QuestionId { get; set; }

        public string SelectedOption { get; set; } = string.Empty;
    }

    public class SubmitAssessmentDto
    {
        public int InternshipId { get; set; }

        public List<SubmitAssessmentAnswerDto> Answers { get; set; } = new();
    }
}
