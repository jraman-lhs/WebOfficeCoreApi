using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Authorize(Roles = "Admin, HR")]
    [Route("api/[controller]")]
    [ApiController]
    public class SalaryAdjustmentController : ControllerBase
    {
        private readonly ISalaryAdjustmentService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public SalaryAdjustmentController(ISalaryAdjustmentService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        [HttpGet("GetSalaryAdjustmentList")]
        public async Task<IActionResult> GetSalaryAdjustmentList(
            [FromQuery] int? deptId,
            [FromQuery] string? month,
            [FromQuery] int year,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? searchEmpName = null,
            [FromQuery] string? searchEmpCode = null,
            [FromQuery] string? searchDesignation = null)
        {
            var result = await _service.GetSalaryAdjustmentListAsync(
                deptId, month, year, pageNumber, pageSize,
                searchEmpName, searchEmpCode, searchDesignation);
            return Ok(result);
        }

        [HttpPost("AddSalaryAdjustment")]
        public async Task<IActionResult> AddSalaryAdjustment([FromBody] List<SalaryAdjustmentDTO> models)
        {
            var result = await _service.AddSalaryAdjustmentAsync(models);
            return Ok(result);
        }

        [HttpPost("UpdateSalaryAdjustment")]
        public async Task<IActionResult> UpdateSalaryAdjustment([FromBody] List<SalaryAdjustmentDTO> models)
        {
            var result = await _service.UpdateSalaryAdjustmentAsync(models);
            return Ok(result);
        }

        [HttpPost("DeleteSalaryAdjustment")]
        public async Task<IActionResult> DeleteSalaryAdjustment([FromBody] List<SalaryAdjustmentDTO> models)
        {
            var result = await _service.DeleteSalaryAdjustmentAsync(models);
            return Ok(result);
        }

    }
}
