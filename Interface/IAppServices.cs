using Microsoft.AspNetCore.Mvc.Rendering;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IAppServices
    {
        Task<ApiResult<List<EmployeeLeaveDTO>>> GetLeaveTypeAsync();
        Task<ApiResult<List<CustomSelectListItem>>> GetEmployeeCodeListAsync(int? DeptId, string month);
    }
}
