using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    [Route("api/[controller]")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public OrderController(IOrderService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        [HttpGet("GetOrderMasterList")]
        public async Task<IActionResult> GetOrderMasterList(
                                        [FromQuery] int? deptId,
                                        [FromQuery] string? month,
                                        [FromQuery] int year,
                                        [FromQuery] int pageNumber = 1,
                                        [FromQuery] int pageSize = 10,
                                        [FromQuery] int companyId = 0,
                                        [FromQuery] int clientId = 0,
                                        [FromQuery] string? searchOrderType = null,
                                        [FromQuery] string? searchRate = null,
                                        [FromQuery] string? searchOrderNo = null,
                                        [FromQuery] string? searchOrderItemNo = null
            )
        {
            var result = await _service.GetOrderMasterListAsync(
                deptId, month, year, pageNumber, pageSize,
                companyId, clientId, searchOrderType , searchRate, searchOrderNo , searchOrderItemNo);
            return Ok(result);
        }

        [HttpPost("AddOrderMaster")]
        public async Task<IActionResult> AddOrderMaster([FromBody] OrderDTO models)
        {
            var result = await _service.AddOrderMasterAsync(models);
            return Ok(result);
        }

        [HttpPost("UpdateOrderMaster")]
        public async Task<IActionResult> UpdateOrderMaster([FromBody] OrderDTO models)
        {
            var result = await _service.UpdateOrderMasterAsync(models);
            return Ok(result);
        }
       
        [HttpPost("DeleteOrderMaster")]
        public async Task<IActionResult> DeleteOrderMaster([FromBody] OrderDTO models)
        {
            var result = await _service.DeleteOrderMasterAsync(models);
            return Ok(result);
        }
    }
}
