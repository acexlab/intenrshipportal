using Microsoft.AspNetCore.Http;

namespace backend.DTOs
{
    public class UploadInternshipPosterDto
    {
        public IFormFile? File { get; set; }
    }
}
