namespace backend.DTOs
{

public class UpdateStudentProfileDto
{
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal Cgpa { get; set; }
    public string Skills { get; set; } = string.Empty;
}
}