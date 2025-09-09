using System.ComponentModel.DataAnnotations;

namespace LHS_WEB_API.Models.ViewModel
{
    public class LoginDto
    {
        [Required(ErrorMessage ="User Name is reuired")]
        public string UserName { get; set; }
        [Required(ErrorMessage ="Password is required")]
        public string Password { get; set; }
    }
}
