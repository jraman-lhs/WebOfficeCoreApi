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
    public class DoWoMasterController : ControllerBase
    {
        private readonly IDoWoMaster _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public DoWoMasterController(IDoWoMaster service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        [HttpGet("GetDoWoMasterList")]
        public async Task<IActionResult> GetDoWoMasterList(
                                       [FromQuery] int? deptId,
                                       [FromQuery] string? month,
                                       [FromQuery] int year,
                                       [FromQuery] int pageNumber = 1,
                                       [FromQuery] int pageSize = 10,
                                       [FromQuery] string? empName = null,
                                       [FromQuery] string? searchEmpCode = null,
                                       [FromQuery] string? searchOrderType = null,
                                       [FromQuery] string? searchRate = null,
                                       [FromQuery] string? searchOrderNo = null,
                                      [FromQuery] string? searchOrderItemNo = null)
            
        {
            var result = await _service.GetDoWoMasterListAsync(
                deptId, month, year, pageNumber, pageSize,
                empName, searchEmpCode, searchOrderType, searchRate, searchOrderNo, searchOrderItemNo);
            return Ok(result);
        }

        [HttpPost("AddDoWoMaster")]
        public async Task<IActionResult> AddDoWoMaster([FromBody] List<DoWoMasterDTO> models)
        {
            var result = await _service.AddDoWoMasterAsync(models);
            return Ok(result);
        }

        [HttpPost("UpdateDoWoMaster")]
        public async Task<IActionResult> UpdateSDoWoMaster([FromBody] List<DoWoMasterDTO> models)
        {
            var result = await _service.UpdateDoWoMasterAsync(models);
            return Ok(result);
        }

        [HttpPost("DeleteDoWoMaster")]
        public async Task<IActionResult> DeleteDoWoMaster([FromBody] List<DoWoMasterDTO> models)
        {
            var result = await _service.DeleteDoWoMasterAsync(models);
            return Ok(result);
        }

    }
}
