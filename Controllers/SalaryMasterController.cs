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
    public class SalaryMasterController : ControllerBase
    {
        private readonly ISalaryMasterService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public SalaryMasterController(ISalaryMasterService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        [HttpGet("GetSalaryMasterList")]
        public async Task<IActionResult> GetSalaryMasterList(
                                        [FromQuery] int? deptId,
                                        [FromQuery] string? month,
                                        [FromQuery] int year,
                                        [FromQuery] int pageNumber = 1,
                                        [FromQuery] int pageSize = 10,
                                        [FromQuery] string? searchName = null,
                                        [FromQuery] string? searchSalType = null,
                                        [FromQuery] string? searchRate = null)
        {
            var result = await _service.GetSalaryMasterListAsync(
                deptId, month, year, pageNumber, pageSize,
                searchName, searchSalType, searchRate);
            return Ok(result);
        }

        [HttpPost("AddSalaryMaster")]
        public async Task<IActionResult> AddSalaryMaster([FromBody] List<SalaryMasterDTO> models)
        {
            var result = await _service.AddSalaryMasterAsync(models);
            return Ok(result);
        }

        [HttpPost("UpdateSalaryMaster")]
        public async Task<IActionResult> UpdateSalaryMaster([FromBody] List<SalaryMasterDTO> models)
        {
            var result = await _service.UpdateSalaryMasterAsync(models);
            return Ok(result);
        }

        [HttpPost("UpdateSalaryMasterTransaction")]
        public async Task<IActionResult> UpdateSalaryMasterTransaction([FromBody] List<SalaryMasterDTO> models)
        {
            var result = await _service.UpdateSalaryTransactionMasterAsync(models);
            return Ok(result);
        }

        [HttpPost("DeleteSalaryMaster")]
        public async Task<IActionResult> DeleteSalaryMaster([FromBody] List<SalaryMasterDTO> models)
        {
            var result = await _service.DeleteSalaryMasterAsync(models);
            return Ok(result);
        }

        //DeleteSalaryMasterTransactionAsync

        [HttpPost("DeleteSalaryMasterTransaction")]
        public async Task<IActionResult> DeleteSalaryMasterTransaction([FromBody] List<SalaryMasterTransaction> models)
        {
            var result = await _service.DeleteSalaryMasterTransactionAsync(models);
            return Ok(result);
        }
    }
}
