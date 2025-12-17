using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IBillingAdviceService
    {
        /// <summary>
        /// Get paged list of Payment Advice with filters
        /// </summary>
        Task<ApiResult<PagedResult<OrderBillingPaymentAdviceDTO>>> GetPaymentAdviceListAsync(
            int? deptId,
            string month,
            int year,
            int pageNumber,
            int pageSize,
            string? searchBillNo,
            int? searchStatus,
            string? searchPaymentAmount
        );

        /// <summary>
        /// Add new Payment Advice (Header + Items)
        /// </summary>
        Task<ApiResult> AddPaymentAdviceAsync(PaymentAdviceAddDTO model);
        Task<ApiResult> DeletePaymentAdvice(int id, OrderBillingPaymentAdviceDTO model);       
    }
}
