using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IOrderService
    {
        Task<ApiResult<PagedResult<OrderDTO>>> GetOrderMasterListAsync(
              int? deptId, string month, int year, int pageNumber, int pageSize,
        string? empName, string? searchEmpCode, string? searchOrderType, string? searchRate, string? searchOrderNo, string? searchOrderItemNo);

        Task<ApiResult> AddOrderMasterAsync(List<OrderDTO> models);
        Task<ApiResult> UpdateOrderMasterAsync(List<OrderDTO> models);
        Task<ApiResult> DeleteOrderMasterAsync(List<OrderDTO> models);


    }
}
