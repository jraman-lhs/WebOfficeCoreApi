using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IOrderService
    {
        Task<ApiResult<PagedResult<OrderDTO>>> GetOrderMasterListAsync(
              int? deptId, string month, int year, int pageNumber, int pageSize,
 int? componyId, int? clientId, string? searchOrderType, string? searchRate, string? searchOrderNo, string? searchOrderItemNo);

        Task<ApiResult> AddOrderMasterAsync(OrderDTO models);
        Task<ApiResult> UpdateOrderMasterAsync(OrderDTO models);
        Task<ApiResult> DeleteOrderMasterAsync(OrderDTO models); 
    }
}


