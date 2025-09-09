using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace LHS_WEB_API.InterfaceServices
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContext;
        private readonly UserManager<ApplicationUser> _userManager;

        public CurrentUserService(IHttpContextAccessor httpContext, UserManager<ApplicationUser> userManager)
        {
            _httpContext = httpContext;
            _userManager = userManager;
        }

        public string UserId => _httpContext.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<ApplicationUser> GetUserAsync()
            => UserId == null ? null : await _userManager.FindByIdAsync(UserId);

        public async Task<IList<string>> GetRolesAsync()
            => UserId == null ? new List<string>() : await _userManager.GetRolesAsync(await GetUserAsync());

        public async Task<string> GetEmpCodeAsync()
        {
            var user = await GetUserAsync();
            return string.IsNullOrWhiteSpace(user?.EmpCode) ? null : user.EmpCode.Trim();
        }
    }

}
