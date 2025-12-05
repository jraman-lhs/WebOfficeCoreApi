using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderItemController : ControllerBase
    {
        private readonly IOrderItemService _orderItemService;

        public OrderItemController(IOrderItemService orderItemService)
        {
            _orderItemService = orderItemService;
        }

        // ---------------------------------------------------------
        // ⭐ GET ORDER ITEM LIST (Paged + Filters)
        // ---------------------------------------------------------
        [HttpGet("GetOrderItemList")]
        public async Task<IActionResult> GetOrderItemList(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] int? orderId = null,
            [FromQuery] string? searchItemNo = null,
            [FromQuery] string? searchItemCode = null,
            [FromQuery] string? searchName = null,
            [FromQuery] string? searchRate = null)
        {
            var response = await _orderItemService.GetOrderItemListAsync(
                pageNumber, pageSize, orderId,
                searchItemNo, searchItemCode, searchName, searchRate);

            return Ok(response);
        }

        // ---------------------------------------------------------
        // ⭐ ADD NEW ORDER ITEMS (Bulk)
        // ---------------------------------------------------------
        [HttpPost("AddOrderItems")]
        public async Task<IActionResult> AddOrderItems([FromBody] List<OrderItemDTO> models)
        {
            var response = await _orderItemService.AddOrderItemAsync(models);
            return Ok(response);
        }

        // ---------------------------------------------------------
        // ⭐ UPDATE ORDER ITEMS (Bulk)
        // ---------------------------------------------------------
        [HttpPut("UpdateOrderItems")]
        public async Task<IActionResult> UpdateOrderItems([FromBody] List<OrderItemDTO> models)
        {
            var response = await _orderItemService.UpdateOrderItemAsync(models);
            return Ok(response);
        }

        // ---------------------------------------------------------
        // ⭐ DELETE ORDER ITEMS (Soft Delete)
        // ---------------------------------------------------------
        [HttpDelete("DeleteOrderItems")]
        public async Task<IActionResult> DeleteOrderItems([FromBody] List<OrderItemDTO> models)
        {
            var response = await _orderItemService.DeleteOrderItemAsync(models);
            return Ok(response);
        }
    }
}
