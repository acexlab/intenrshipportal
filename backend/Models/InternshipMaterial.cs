using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Models
{
    public class InternshipMaterial
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int InternshipId { get; set; }

        [Required]
        [MaxLength(260)]
        public string FileName { get; set; }

        [Required]
        [MaxLength(1024)]
        public string FilePath { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("InternshipId")]
        public Internship Internship { get; set; }
    }
}
