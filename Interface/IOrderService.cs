using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IOrderService
    {
        Task<ApiResult<PagedResult<OrderDTO>>> GetOrderMasterListAsync(
              int? deptId, string month, int year, int pageNumber, int pageSize,
 int? componyId, int? clientId, string? searchOrderType, string? searchRate, string? searchOrderNo, string? searchOrderItemNo, string vendorId);

        Task<ApiResult> AddOrderMasterAsync(List<OrderDTO> models);
        Task<ApiResult> UpdateOrderMasterAsync(List<OrderDTO> models);
        Task<ApiResult> DeleteOrderMasterAsync(List<OrderDTO> models);


    }
}


