using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IOrderItemService
    {
        /// <summary>
        /// Get Order Items (Paged + Filters)
        /// </summary>
        Task<ApiResult<PagedResult<OrderItemDTO>>> GetOrderItemListAsync(
            int pageNumber,
            int pageSize,
            int? orderId,
            string? searchItemNo,
            string? searchItemCode,
            string? searchName,
            string? searchRate
        );

        /// <summary>
        /// Add New Order Items (Bulk)
        /// </summary>
        Task<ApiResult> AddOrderItemAsync(List<OrderItemDTO> models);

        /// <summary>
        /// Update Existing Order Items (Bulk)
        /// </summary>
        Task<ApiResult> UpdateOrderItemAsync(List<OrderItemDTO> models);

        /// <summary>
        /// Soft Delete Order Items (Bulk)
        /// </summary>
        Task<ApiResult> DeleteOrderItemAsync(List<OrderItemDTO> models);
    }
}
