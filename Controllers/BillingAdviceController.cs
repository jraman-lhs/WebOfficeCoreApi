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
    public class BillingAdviceController : ControllerBase
    {
        private readonly IBillingAdviceService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public BillingAdviceController(IBillingAdviceService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        // ------------------------------------------------------------
        // GET : Payment Advice List (Paged + Filters)
        // ------------------------------------------------------------
        [HttpGet("GetPaymentAdviceList")]
        public async Task<IActionResult> GetPaymentAdviceList(
            [FromQuery] int? deptId,
            [FromQuery] string? month,
            [FromQuery] int year,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? searchBillNo = null,
            [FromQuery] int? searchStatus = null,
            [FromQuery] string? searchPaymentAmount = null)
        {
            var result = await _service.GetPaymentAdviceListAsync(
                deptId,
                month,
                year,
                pageNumber,
                pageSize,
                searchBillNo,
                searchStatus,
                searchPaymentAmount
            );

            return Ok(result);
        }

        // ------------------------------------------------------------
        // POST : Add Payment Advice (Header + Items)
        // ------------------------------------------------------------
        [HttpPost("AddPaymentAdvice")]
        public async Task<IActionResult> AddPaymentAdvice(
            [FromBody] PaymentAdviceAddDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _service.AddPaymentAdviceAsync(model);
            return Ok(result);
        }

        [HttpPut("DeletePaymentAdvice/{id}")]
        public async Task<IActionResult> DeletePaymentAdvice(int id, [FromBody] OrderBillingPaymentAdviceDTO model)
        {         
            var result = await _service.DeletePaymentAdvice(id, model);
            return Ok(result);
        }
    }

}
