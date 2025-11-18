using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IDoWoMaster
    {

        Task<ApiResult<PagedResult<DoWoMasterDTO>>> GetDoWoMasterListAsync(
               int? deptId, string month, int year, int pageNumber, int pageSize,
         string? searchName, string? searchEmpCode, string? searchSalType, string? searchRate, string? searchOrderNo, string? searchOrderItemNo);

        Task<ApiResult> AddDoWoMasterAsync(List<DoWoMasterDTO> models);
        Task<ApiResult> UpdateDoWoMasterAsync(List<DoWoMasterDTO> models);
        Task<ApiResult> DeleteDoWoMasterAsync(List<DoWoMasterDTO> models);
    }
}
