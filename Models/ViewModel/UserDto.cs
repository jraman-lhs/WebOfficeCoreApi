using LHS_WEB_API.Services;

namespace LHS_WEB_API.Models.ViewModel
{
    public class UserDto
    {
        public string FirstName {  get; set; }
        public string LastName { get; set; }
        public string UserName { get; set; }
        public string EmpCode { get; set; }
        public string Token { get; set; }
        public List<string> Roles { get; set; }
    }
}
