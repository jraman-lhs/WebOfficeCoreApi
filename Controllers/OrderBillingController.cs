using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    [Route("api/[controller]")]
    [ApiController]
    public class OrderBillingController : ControllerBase
    {
        private readonly IOrderBillingService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public OrderBillingController(IOrderBillingService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }


        // --------------------------------------------------------------------
        // 1️⃣ GET LIST (Paginated with filters)
        // --------------------------------------------------------------------
        [HttpGet("GetOrderBillingList")]
        public async Task<IActionResult> GetOrderBillingList(
            [FromQuery] int? deptId,
            [FromQuery] string? month,
            [FromQuery] int year,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? searchBillNo = null,
            [FromQuery] int? searchStatus = null,
            [FromQuery] string? searchBillAmount = null)
        {
            var result = await _service.GetOrderBillingListAsync(
                deptId, month, year, pageNumber, pageSize,
                searchBillNo, searchStatus, searchBillAmount);

            return Ok(result);
        }

        // --------------------------------------------------------------------
        // 2️⃣ ADD ORDER BILLING
        // --------------------------------------------------------------------
        [HttpPost("AddOrderBilling")]
        public async Task<IActionResult> AddOrderBilling([FromBody] OrderBillingAddDTO model)
        {
            var result = await _service.AddOrderBillingAsync(model);
            return Ok(result);
        }

        // --------------------------------------------------------------------
        // 2️⃣ UPDATE ORDER BILLING
        // --------------------------------------------------------------------
        [HttpPut("UpdateOrderBilling/{id}")]
        public async Task<IActionResult> UpdateOrderBilling(int id, [FromBody] OrderBillingAddDTO model)
        {
            if (id <= 0)
                return BadRequest(new ApiResult { IsSuccessful = false, Message = "Invalid Order Billing Id." });

            var result = await _service.UpdateOrderBillingAsync(id, model);
            return Ok(result);
        }


        [HttpPut("DeleteOrderBilling/{id}")]
        public async Task<IActionResult> DeleteOrderBilling(int id, [FromBody] OrderBillingAddDTO model)
        {
            if (id <= 0)
                return BadRequest(new ApiResult { IsSuccessful = false, Message = "Invalid Order Billing Id." });

            var result = await _service.DeleteOrderBilling(id, model);
            return Ok(result);
        }


        // --------------------------------------------------------------------
        // 3️⃣ GET BILLING BY ID
        // --------------------------------------------------------------------
        [HttpGet("GetOrderBillingById/{id}")]
        public async Task<IActionResult> GetOrderBillingById(int id)
        {
            var result = await _service.GetOrderBillingByIdAsync(id);
            return Ok(result);
        }


        [HttpGet("GetOrderItemsId")]
        public async Task<ActionResult<List<OrderItemAttendanceDTO>>> GetOrderItemsId(
                                                                       int orderItemId,
                                                                         int orderId,
                                                                       string fromDate,
                                                                       string toDate)
        {
            var data = await _service.GetOrderItemsIdAsync(orderItemId, orderId, fromDate, toDate);
            return Ok(data);
        }


        [HttpGet("GetOrderItems/{orderId}")]
        public async Task<IActionResult> GetOrderItems(int orderId)
        {
            var result = await _service.GetOrderItemsAsync(orderId);
            return Ok(result);
        }


        [HttpGet("ExportOrderFilesAsync")]
        public async Task<IActionResult> ExportOrderFilesAsync(string Month = "", int Year = 0, int? deptId = 0)
        {
            var result = await _service.ExportOrderBillingTxtFilesAsync(Month, Year, deptId);

            if (result.FileBytes == null || result.FileBytes.Length == 0)
                return NotFound("No records found for given month and year.");

            return File(result.FileBytes, "application/zip", result.FileName);
        }

        // --------------------------------------------------------------------
        // 4️⃣ UPDATE BILLING
        // --------------------------------------------------------------------
        //[HttpPut("UpdateOrderBilling")]
        //public async Task<IActionResult> UpdateOrderBilling([FromBody] OrderBillingUpdateDTO model)
        //{
        //    var result = await _service.UpdateOrderBillingAsync(model);
        //    return Ok(result);
        //}

        // --------------------------------------------------------------------
        // 5️⃣ DELETE BILLING (Soft Delete)
        // --------------------------------------------------------------------
        //[HttpDelete("DeleteOrderBilling/{id}")]
        //public async Task<IActionResult> DeleteOrderBilling(int id)
        //{
        //    var result = await _service.DeleteOrderBillingAsync(id);
        //    return Ok(result);
        //}

        // --------------------------------------------------------------------
        // 6️⃣ CHANGE STATUS (Workflow)
        // --------------------------------------------------------------------
        //[HttpPost("UpdateBillingStatus")]
        //public async Task<IActionResult> UpdateBillingStatus(
        //    [FromQuery] int billingId,
        //    [FromQuery] int statusCode,
        //    [FromQuery] string? remarks = null)
        //{
        //    var result = await _service.UpdateBillingStatusAsync(billingId, statusCode, remarks);
        //    return Ok(result);
        //}

        [HttpPost("summary")]
        public async Task<IActionResult> GetOrderBillAdviceDashboard(
        [FromBody] OrderAdviceDashboardFilters filter)
        {
            var result = await _service
                .GetOrderBillAdviceDashboardAsync(filter);
            return Ok(result);
        }


        /// <summary>
        /// Download filtered Order & Payment Advice Excel
        /// </summary>
    
        [HttpPost("downloadExcel")]
        public IActionResult OrderBillingDashboardExcel([FromBody] OrderAdviceDashboardFilters filter)
        {
            var excelData = _service.GenerateOrderBillingDashboardExcel(filter);
            return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "OrderBillingDashboard.xlsx");
        }
    }
}
