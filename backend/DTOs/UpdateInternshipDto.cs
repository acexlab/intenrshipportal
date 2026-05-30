namespace backend.DTOs
{
    public class UpdateInternshipDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string TechStack { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public int MaxApplications { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
        public string Updates { get; set; } = string.Empty;
        public int Status { get; set; }
        public bool IsFeedbackEnabled { get; set; }
        public int AssessmentQuestionCount { get; set; }
        public bool IsAssessmentEnabled { get; set; }

        public string RequiredDepartment { get; set; } = string.Empty;
        public int MinimumYear { get; set; }
        public decimal MinimumCgpa { get; set; }
        public string RequiredSkills { get; set; } = string.Empty;

        public List<InternshipQuestionDto> Questions { get; set; } = new();
    }
}
