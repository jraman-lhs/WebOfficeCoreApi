using Microsoft.AspNetCore.Mvc.Rendering;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IAppServices
    {
        Task<ApiResult<List<EmployeeLeaveDTO>>> GetLeaveTypeAsync(string empCode = null, string month = null, int year = 0);             
        Task<ApiResult<List<CustomSelectListItem>>> GetEmployeeCodeListAsync(int? DeptId, string month ,int? Year);
        Task<ApiResult<List<CustomSelectListItem>>> GetEmployeeListAsync(int? DeptId);
        Task<ApiResult<List<CustomSelectListItem>>> GetDepartmentAsync();
        Task<ApiResult<List<CustomSelectListItem>>> GetDepartmentByClientIdAsync(int? ClientId = 0);
        Task<ApiResult<List<CustomSelectListItem>>> GetSalaryMasterAsync();
        Task<ApiResult<List<CustomSelectListItem>>> GetClientListAsync();
        Task<ApiResult<List<CustomSelectListItem>>> GetCompanyListAsync();
        Task<ApiResult<List<CustomSelectListItem>>> GetOrderListAsync(int companyId, int clientId, int deptId);
        Task<ApiResult<List<CustomSelectListItem>>> GetOrderStatusListAsync();        
        Task<ApiResult<List<OrderBillingDTO>>> GetOrderBillingNoListAsync(int? companyId, int? clientId, int? deptId);               
        Task<ApiResult<List<CustomSelectListItem>>> GetEmployeeIdListAsync(int? DeptId, string month, int? Year);
        Task<ApiResult<List<DocumentMasterDTO>>> GetDocumentMasterListAsync(string empCode = null, int empId = 0);

    }
}
