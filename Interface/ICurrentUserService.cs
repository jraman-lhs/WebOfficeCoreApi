using LHS_WEB_API.Models.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface ICurrentUserService
    {
        string UserId { get; }
        Task<ApplicationUser> GetUserAsync();
        Task<IList<string>> GetRolesAsync();
    }
}
