using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public AttendanceController(IAttendanceService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }


        [HttpPost("GetEmployeeMonthlyAttendacne")]
        public async Task<ActionResult<List<EmployeeAttendanceDTO>>> GetEmployeeMonthlyAttendacne([FromBody] MonthlyAttendanceRequest request)
        {
            var data = await _service.GetEmployeeMonthlyAttendanceAsync(request.DeptId, request.Month,request.Year);
            //if (data == null || !data.Data.Any())
            //    return NotFound();
            return Ok(data);
        }

    }
}
