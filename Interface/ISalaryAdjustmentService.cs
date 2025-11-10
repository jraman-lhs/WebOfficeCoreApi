using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface ISalaryAdjustmentService
    {

        Task<ApiResult<PagedResult<SalaryAdjustmentDTO>>> GetSalaryAdjustmentListAsync(
       int? deptId, string month, int year, int pageNumber, int pageSize,
       string? searchEmpName, string? searchEmpCode, string? searchDesignation);

        Task<ApiResult> AddSalaryAdjustmentAsync(List<SalaryAdjustmentDTO> models);
        Task<ApiResult> UpdateSalaryAdjustmentAsync(List<SalaryAdjustmentDTO> models);
        Task<ApiResult> DeleteSalaryAdjustmentAsync(List<SalaryAdjustmentDTO> models);
    }
}
