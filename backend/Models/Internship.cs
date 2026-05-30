namespace backend.Models
{
    public class Internship
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string TechStack { get; set; } = string.Empty;

        public string Company { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public int MaxApplications { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public int Status { get; set; }

        public string Updates { get; set; } = string.Empty;

        public bool IsFeedbackEnabled { get; set; }

        public bool IsAssessmentEnabled { get; set; }

        public string PosterFileName { get; set; } = string.Empty;

        public string PosterFilePath { get; set; } = string.Empty;

        public int AssessmentQuestionCount { get; set; }

        public int CreatorId { get; set; }

        public User? Creator { get; set; }

        public ICollection<InternshipQuestion> Questions { get; set; } = new List<InternshipQuestion>();


        public string RequiredDepartment { get; set; } = string.Empty;
        public int MinimumYear { get; set; }
        public decimal MinimumCgpa { get; set; }
        public string RequiredSkills { get; set; } = string.Empty;
    }
}
