using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IBillingAdviceService
    {      
        Task<ApiResult<PagedResult<OrderBillingDTO>>> GetBillingAdviceListAsync(
            int? deptId,
            string month,
            int year,
            int pageNumber,
            int pageSize,
            string? searchBillNo,
            int? searchStatus,
            string? searchBillAmount);

        Task<ApiResult> AddBillingAdviceAsync(OrderBillingAddDTO model);
        //Task<ApiResult<OrderBillingDTO>> GetBillingAdviceByIdAsync(int id);
        //Task<ApiResult<List<OrderItemAttendanceDTO>>> GetOrderItemsIdAsync(
        //    int orderItemId,
        //       int orderId,
        //    string fromDate,
        //    string toDate);


       // Task<(byte[] FileBytes, string FileName)> ExportOrderBillingTxtFilesAsync(string Month = "", int Year = 0, int? deptId = 0);

       // Task<ApiResult> UpdateOrderBillingAsync(OrderBillingUpdateDTO model);

        //Task<ApiResult> DeleteOrderBillingAsync(int id);

        //Task<ApiResult> UpdateBillingStatusAsync(int billingId, int statusCode, string? remarks);
    }
}
