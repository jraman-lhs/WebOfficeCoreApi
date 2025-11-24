using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface ISalaryMasterService
    {
        Task<ApiResult<PagedResult<SalaryMasterDTO>>> GetSalaryMasterListAsync(
       int? deptId, string month, int year, int pageNumber, int pageSize,
       string? searchName, string? searchSalType, string? searchRate);

        Task<ApiResult> AddSalaryMasterAsync(List<SalaryMasterDTO> models);
        Task<ApiResult> UpdateSalaryMasterAsync(List<SalaryMasterDTO> models);
        Task<ApiResult> DeleteSalaryMasterAsync(List<SalaryMasterDTO> models);        
        Task<ApiResult> UpdateSalaryTransactionMasterAsync(List<SalaryMasterDTO> models);

        Task<ApiResult> DeleteSalaryMasterTransactionAsync(List<SalaryMasterTransaction> models);
    }
}
