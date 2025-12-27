using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AppController : ControllerBase
    {
        private readonly IAppServices _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public AppController(IAppServices service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        #region Leave
        [HttpGet("GetLeaveTypeMaster")]
        public async Task<ActionResult<LeaveTypeMaster>> GetLeaveTypeMaster([FromQuery] string empCode=null , [FromQuery] string month = null, [FromQuery] int year = 0)
        {
            var data = await _service.GetLeaveTypeAsync(empCode,month,year);
            //if (data == null) return NotFound();
            return Ok(data);
        }   
        #endregion

        #region Employee
        [HttpPost("GetEmployeeCodeList")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetEmployeeCodeList([FromBody] EmployeeCodeListRequest request)
        {
            var data = await _service.GetEmployeeCodeListAsync(request.DeptId, request.Month ,request.Year);        
            return Ok(data);
        }

        [HttpPost("GetEmployeeIdList")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetEmployeeIdList([FromBody] EmployeeCodeListRequest request)
        {
            var data = await _service.GetEmployeeIdListAsync(request.DeptId, request.Month, request.Year);
            return Ok(data);
        }

        [HttpPost("GetEmployeeList")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetEmployeeList([FromBody] EmployeeCodeListRequest request)
        {
            var data = await _service.GetEmployeeListAsync(request.DeptId);
            return Ok(data);
        }
        #endregion

        #region Department
        [HttpGet("GetDepartment")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetDepartment()
        {
            var data = await _service.GetDepartmentAsync();         
            return Ok(data);
        }


        [HttpGet("GetDepartmentByClientId/{clientId}")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetDepartmentByClientId(int? clientId = 0)
        {
            var data = await _service.GetDepartmentByClientIdAsync(clientId);
            return Ok(data);
        }
        #endregion


        [HttpGet("GetSalaryMaster")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetSalaryMaster()
        {
            var data = await _service.GetSalaryMasterAsync();     
            return Ok(data);
        }


        [HttpGet("GetClient")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetClient()
        {
            var data = await _service.GetClientListAsync();         
            return Ok(data);
        }


        [HttpGet("GetCompany")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetCompany()
        {
            var data = await _service.GetCompanyListAsync();       
            return Ok(data);
        }

        [HttpGet("GetOrderList")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetOrderList(int companyId, int clientId, int deptId)
        {
            var data = await _service.GetOrderListAsync(companyId,clientId,deptId);
            return Ok(data);
        }

        [HttpGet("GetOrderStatusList")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetOrderStatusList()
        {
            var data = await _service.GetOrderStatusListAsync();
            return Ok(data);
        }
        
        [HttpGet("GetOrderBillingNoList")]
        public async Task<ActionResult<List<CustomSelectListItem>>> GetOrderBillingNoList(int? companyId, int? clientId, int? deptId)
        {
            var data = await _service.GetOrderBillingNoListAsync(companyId, clientId, deptId);
            return Ok(data);
        }


        [HttpGet("DocumentMasterListAsync")]
        public async Task<ActionResult<List<DocumentMasterDTO>>> DocumentMasterListAsync(string empCode = null, int empId = 0)
        {
            var data = await _service.GetDocumentMasterListAsync(empCode, empId);
            return Ok(data);
        }
    }
}
