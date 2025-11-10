using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface ISpecialAllowanceService
    {
        Task<ApiResult<PagedResult<SalarySpecialAllowanceDTO>>> GetSalaryAllowancesListAsync(
        int? deptId, string month, int year, int pageNumber, int pageSize,
        string? searchEmpName, string? searchEmpCode, string? searchDesignation);

        Task<ApiResult> AddSpecialAllowanceAsync(List<SalarySpecialAllowanceDTO> models);
        Task<ApiResult> UpdateSpecialAllowanceAsync(List<SalarySpecialAllowanceDTO> models);
        Task<ApiResult> DeleteSpecialAllowanceAsync(List<SalarySpecialAllowanceDTO> models);
    }
       
}
