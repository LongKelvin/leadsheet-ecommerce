using System.ComponentModel.DataAnnotations;

namespace UserService.Api.Models.UserProfiles
{
    public class UpdateProfileImageRequest
    {
        [Required(ErrorMessage = "Image file is required")]
        public IFormFile? ImageFile { get; set; }
    }
}
