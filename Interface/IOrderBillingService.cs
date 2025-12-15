using LHS_WEB_API.Helper;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IOrderBillingService
    {
        /// <summary>
        /// Get paginated list of Order Billings with filters.
        /// </summary>
        Task<ApiResult<PagedResult<OrderBillingDTO>>> GetOrderBillingListAsync(
            int? deptId,
            string month,
            int year,
            int pageNumber,
            int pageSize,
            string? searchBillNo,
            int? searchStatus,
            string? searchBillAmount);

        /// <summary>
        /// Create a new Order Billing with Items & Transaction.
        /// </summary>
        Task<ApiResult> AddOrderBillingAsync(OrderBillingAddDTO model);
        Task<ApiResult> UpdateOrderBillingAsync(int id, OrderBillingAddDTO model);

        Task<ApiResult> DeleteOrderBilling(int id, OrderBillingAddDTO model);
        /// <summary>
        /// Get one Order Billing by Id (full detail view).
        /// </summary>
        Task<ApiResult<OrderBillingDTO>> GetOrderBillingByIdAsync(int id);
        Task<ApiResult<List<OrderItemDTO>>> GetOrderItemsAsync(int orderId);
        /// <summary>
        /// Get Order Item attendance / quantity by orderItemId and date range.
        /// </summary>
        Task<ApiResult<List<OrderItemAttendanceDTO>>> GetOrderItemsIdAsync(
            int orderItemId,
               int orderId,
            string fromDate,
            string toDate);


        Task<(byte[] FileBytes, string FileName)> ExportOrderBillingTxtFilesAsync(string Month = "", int Year = 0, int? deptId = 0);
        /// <summary>
        /// Update an existing Order Billing.
        /// </summary>
       // Task<ApiResult> UpdateOrderBillingAsync(OrderBillingUpdateDTO model);

        /// <summary>
        /// Delete (soft delete) an Order Billing.
        /// </summary>
        //Task<ApiResult> DeleteOrderBillingAsync(int id);

        /// <summary>
        /// Change Billing status & add Transaction entry.
        /// </summary>
        //Task<ApiResult> UpdateBillingStatusAsync(int billingId, int statusCode, string? remarks);
    }
}
