using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace backend.DTOs
{
    public class UploadInternshipMaterialDto
    {
        [Required]
        public IFormFile File { get; set; }
    }
}
