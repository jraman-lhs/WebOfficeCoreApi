using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IProTaxMasterService
    {
        Task<ApiResult<PagedResult<SalaryMasterDTO>>> GetProfessionalTaxMasterListAsync(
                      int? deptId, string month, int year, int pageNumber, int pageSize,
                      string? searchName, string? searchSalType, string? searchRate);

        Task<ApiResult> AddProfessionalTaxMasterAsync(List<SalaryMasterDTO> models);
        Task<ApiResult> UpdateProfessionalTaxMasterAsync(List<SalaryMasterDTO> models);
        Task<ApiResult> DeleteProfessionalTaxMasterAsync(List<SalaryMasterDTO> models);        
       
    }
}
