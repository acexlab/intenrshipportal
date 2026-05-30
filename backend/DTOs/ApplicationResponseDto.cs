namespace backend.DTOs
{
    public class ApplicationResponseDto
    {
        public int Id { get; set; }
        public string StudentName { get; set; }
        public string InternshipTitle { get; set; }
        public int Status { get; set; }
        public DateTime AppliedAt { get; set; }
    }
}
