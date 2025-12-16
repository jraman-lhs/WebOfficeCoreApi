using DocumentFormat.OpenXml.Bibliography;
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
    public class SalaryProcessController : ControllerBase
    {
        private readonly ISalaryProcessService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public SalaryProcessController(ISalaryProcessService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }


        [HttpPost("ProcessSalary")]
        public async Task<IActionResult> ProcessSalary([FromBody] List<EmployeeAttendanceDTO> attendanceModels)
        {
            var result = await _service.ProcessSalary(attendanceModels);
            return Ok(result);
        }


        [HttpGet("ViewSalary")]
        public async Task<IActionResult> ViewSalary([FromQuery] int? deptId, [FromQuery] string? month, [FromQuery] int year)
        {
            var result = await _service.ViewSalaryAsync(deptId, month, year);
            return Ok(result);
        }



        [HttpGet("ViewSalaryPaged")]
        public async Task<IActionResult> ViewSalaryPaged(
    [FromQuery] int? deptId,
    [FromQuery] string? month,
    [FromQuery] int year,
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10,
    [FromQuery] string? searchEmpName = null,
    [FromQuery] string? searchEmpCode = null,
    [FromQuery] string? searchDesignation = null)
        {
            var result = await _service.ViewSalaryPagedAsync(
                deptId, month, year, pageNumber, pageSize,
                searchEmpName, searchEmpCode, searchDesignation);
            return Ok(result);
        }


        /// <summary>
        /// Get salary dashboard summary and details
        /// </summary>
        [HttpPost("summary")]
        public async Task<IActionResult> GetSalaryDashboard(
            [FromBody] SalaryDashboardFilters filter)
        {           
            var result = await _service
                .GetSalaryDashboardAsync(filter);         
            return Ok(result);
        }


        [HttpGet("ExportTxtFiles")]
        public async Task<IActionResult> ExportTxtFilesAsync(string Month = "", int Year = 0 ,int? deptId = 0)
        {
            var result = await _service.ExportTxtFilesAsync(Month, Year, deptId);

            if (result.FileBytes == null || result.FileBytes.Length == 0)
                return NotFound("No records found for given month and year.");

            return File(result.FileBytes, "application/zip", result.FileName);
        }


        [HttpGet("ExportSalariesToExcel")]
        public async Task<IActionResult> ExportSalariesToExcel(string Month = "", int Year = 0 , int? deptId = 0)
        {
            if (string.IsNullOrEmpty(Month) || Year == 0)
                return BadRequest("Month and Year are required.");

            var fileBytes = await _service.ExportSalariesToExcelAsync(Month, Year , deptId);

            if (fileBytes == null || fileBytes.Length == 0)
                return NotFound("No salary records found for the given month and year.");

            string filename = $"SALARIES FOR {Month.ToUpper()} {Year}.xlsx";
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename);
        }

        //[HttpGet("ExportSalariesToPdf")]
        //public async Task<IActionResult> ExportSalariesToPdf(string Month = "", int Year = 0, int? deptId = 0)
        //{
        //    if (string.IsNullOrEmpty(Month) || Year == 0)
        //        return BadRequest("Month and Year are required.");

        //    var fileBytes = await _service.ExportSalariesToPdfAsync(Month, Year, deptId);

        //    if (fileBytes == null || fileBytes.Length == 0)
        //        return NotFound("No salary records found for the given month and year.");

        //    string filename = $"SALARIES_FOR_{Month.ToUpper()}_{Year}.pdf";
        //    return File(fileBytes, "application/pdf", filename);
        //}


        [HttpGet("ExportSalariesToPdf")]
        public async Task<IActionResult> ExportSalariesToPdf(string Month = "", int Year = 0, int? deptId = 0 ,string checkNoBob = "" ,string checkNoOther = "" , string firstAccNo = "", string secondAccNo = "")
        {
            if (string.IsNullOrEmpty(Month) || Year == 0)
                return BadRequest("Month and Year are required.");

            var pdfResult = await _service.ExportSalariesToPdfAsync(Month, Year, deptId , checkNoBob, checkNoOther , firstAccNo , secondAccNo);

            if ((pdfResult.BankOfBarodaPdf == null || pdfResult.BankOfBarodaPdf.Length == 0) &&
                (pdfResult.OtherBanksPdf == null || pdfResult.OtherBanksPdf.Length == 0))
            {
                return NotFound("No salary records found for the given month and year.");
            }

            // Return as JSON with base64 strings
            return Ok(new
            {
                bankOfBarodaPdf = pdfResult.BankOfBarodaPdf != null ? Convert.ToBase64String(pdfResult.BankOfBarodaPdf) : null,
                otherBanksPdf = pdfResult.OtherBanksPdf != null ? Convert.ToBase64String(pdfResult.OtherBanksPdf) : null
            });
        }


        #region processed salary delete

        [HttpPost("DeleteProcessedSalary")]
        public async Task<IActionResult> DeleteProcessedSalary([FromBody] List<EmployeeProcessedSalaryDTO> processedSalaryModels)
        {
            var result = await _service.DeleteProcessedSalary(processedSalaryModels);
            return Ok(result);
        }

        #endregion


        [HttpGet("HRMasterMapping")]
        public async Task<IActionResult> GetHRMasterMapping(
        int pageNumber = 1,
        int pageSize = 20,
        string? sortColumn = null,
        string? sortDirection = "asc",
        int? tenantId = null,
        int? clientId = null,
        int? companyId = null,
        int? empId = null)
        {
            var result = await _service.GetHRMasterMappingAsync(
                tenantId, clientId, companyId, empId,
                pageNumber, pageSize,
                sortColumn, sortDirection
            );

            return Ok(result);
        }


        #region Excel Download

        [HttpPost("DownloadTemplateWithData")]
        public IActionResult DownloadTemplateWithData([FromBody] SalaryDashboardFilters filter)
        {
            var excelData = _service.GenerateSalaryDashboardExcel(filter);         
            return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "SalaryDashboardData.xlsx");
        }

        #endregion

    }
}
