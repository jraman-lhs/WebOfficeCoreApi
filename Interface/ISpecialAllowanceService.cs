using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface ISpecialAllowanceService
    {
        Task<ApiResult<PagedResult<SalaryInfo>>> GetSalaryAllowancesListAsync(
        int? deptId, string month, int year, int pageNumber, int pageSize,
        string? searchEmpName, string? searchEmpCode, string? searchDesignation);
    }
}
