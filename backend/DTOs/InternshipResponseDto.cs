namespace backend.DTOs
{
    public class InternshipResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string TechStack { get; set; }
        public int MaxApplications { get; set; }
    }
}
