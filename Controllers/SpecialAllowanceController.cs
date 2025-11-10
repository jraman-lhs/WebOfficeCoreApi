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
    public class SpecialAllowanceController : ControllerBase
    {
        private readonly ISpecialAllowanceService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public SpecialAllowanceController(ISpecialAllowanceService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        [HttpGet("GetSalaryAllowancesList")]
        public async Task<IActionResult> GetSalaryAllowancesList(
            [FromQuery] int? deptId,
            [FromQuery] string? month,
            [FromQuery] int year,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? searchEmpName = null,
            [FromQuery] string? searchEmpCode = null,
            [FromQuery] string? searchDesignation = null)
        {
            var result = await _service.GetSalaryAllowancesListAsync(
                deptId, month, year, pageNumber, pageSize,
                searchEmpName, searchEmpCode, searchDesignation);
            return Ok(result);
        }

        [HttpPost("AddSpecialAllowance")]
        public async Task<IActionResult> AddSpecialAllowance([FromBody] List<SalarySpecialAllowanceDTO> models)
        {
            var result = await _service.AddSpecialAllowanceAsync(models);
            return Ok(result);
        }

        [HttpPost("UpdateSpecialAllowance")]
        public async Task<IActionResult> UpdateSpecialAllowance([FromBody] List<SalarySpecialAllowanceDTO> models)
        {
            var result = await _service.UpdateSpecialAllowanceAsync(models);
            return Ok(result);
        }

        [HttpPost("DeleteSpecialAllowance")]
        public async Task<IActionResult> DeleteSpecialAllowance([FromBody] List<SalarySpecialAllowanceDTO> models)
        {
            var result = await _service.DeleteSpecialAllowanceAsync(models);
            return Ok(result);
        }
    }
}
