using System.ComponentModel.DataAnnotations;

namespace LHS_WEB_API.Models.ViewModel
{
    public class RegisterDto
    {
        [Required]
        [StringLength(15,MinimumLength =5,ErrorMessage ="First name at least {2} and maximum {1} characters.")]
        public string FirstName { get; set; }
        [Required]
        [StringLength(15, MinimumLength = 5, ErrorMessage = "First name at least {2} and maximum {1} characters.")]
        public string LastName { get; set; }
        [Required]
        [RegularExpression("^[\\w-\\.]+@([\\w-]+\\.)+[\\w-]{2,4}$")]
        public string Email { get; set; }
        [Required]
        [StringLength(15, MinimumLength = 8, ErrorMessage = "First name at least {2} and maximum {1} characters.")]
        public string Password { get; set; }
    }
}
