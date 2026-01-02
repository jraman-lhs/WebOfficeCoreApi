using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;
using System.Globalization;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;
using LHS_WEB_API.Data;
using Microsoft.AspNetCore.Identity;

namespace LHS_WEB_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeeController : ControllerBase
    {
        private readonly IEmployeeService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public EmployeeController(IEmployeeService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
        }

        [Authorize(Policy = "RequireAdminRole")]
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll(
                    [FromQuery] int page = 0,
                    [FromQuery] int pageSize = 10,
                    [FromQuery] string? sortField = null,
                    [FromQuery] string? sortDirection = "asc")
        {
            // Parse filters from query string
            var filters = new Dictionary<string, string>();
            foreach (var key in Request.Query.Keys)
            {
                if (key.StartsWith("filter_"))
                {
                    var prop = key.Replace("filter_", "");
                    var value = Request.Query[key];
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        filters[prop] = value!;
                    }
                }
            }

            var query = new EmployeeQueryParameters
            {
                Page = page,
                PageSize = pageSize,
                SortField = sortField,
                SortDirection = sortDirection,
                Filters = filters
            };

            var (items, totalCount) = await _service.GetFilteredAsync(query);

            return Ok(new
            {
                items,
                totalCount
            });
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<Employee>> GetById(int id)
        {
            var emp = await _service.GetByIdAsync(id);
            if (emp == null) return NotFound();
            return Ok(emp);
        }


        [HttpGet("GetEmployeeByUserName")]
        public async Task<ActionResult<EmployeeDTO>> GetEmployeeByUserName(string userName)
        {
            var emp = await _service.GetEmployeeByUserName(userName);
            if (emp == null) return NotFound();
            return Ok(emp);
        }


        
        [HttpGet("GetEmployeeWODUserName")]
        public async Task<ActionResult<EmployeeWODS>> GetEmployeeWODUserName(string userName)
        {
            var wods = await _service.GetEmployeeWODUserName(userName);
            if (wods == null) return NotFound();
            return Ok(wods);
        }

        [HttpPost("Add")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<Employee>> Add([FromForm] EmployeeDTO employeeDto)
        {
            if (!string.IsNullOrEmpty(employeeDto.EmployeeBanksJson))
            {
                try
                {
                    employeeDto.EmployeeBanks = JsonConvert.DeserializeObject<List<EmployeeBankDTO>>(employeeDto.EmployeeBanksJson);
                }
                catch (JsonException)
                {
                    return BadRequest("Invalid JSON format for employee banks.");
                }
            }
            //var dob = DateTime.TryParse(employeeDto.DOB, out var parsedDob) ? parsedDob : (DateTime?)null;
            //var doj = DateTime.TryParse(employeeDto.DOJ, out var parsedDoj) ? parsedDoj : (DateTime?)null;

            var cleanedDob = employeeDto.DOB?.Trim('"');
            var cleanedDoj = employeeDto.DOJ?.Trim('"');

            var dob = DateTime.TryParseExact(
                cleanedDob,
                "yyyy-MM-ddTHH:mm:ss.fffZ",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var parsedDob) ? parsedDob : (DateTime?)null;

            var doj = DateTime.TryParseExact(
                cleanedDoj,
                "yyyy-MM-ddTHH:mm:ss.fffZ",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var parsedDoj) ? parsedDoj : (DateTime?)null;


            var employee = MapToEmployee(employeeDto, dob, doj);
            var created = await _service.AddWithAttachmentsAsync(
                employee,
                employeeDto.Image,
                employeeDto.Resume,
                employeeDto.Aadhaar,
                employeeDto.Pan,
                employeeDto.HigherQualificationDoc,
                employeeDto.PoliceVerification,
                employeeDto.Passport,
                employeeDto.BankPassbookDoc,
                employeeDto.OtherDocs);
            //return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            return Ok();
        }

        [HttpPost("Update/{id}")]
        [Consumes("application/json")]
        public async Task<ActionResult<Employee>> Update(int id, [FromBody] EmployeeUpdateDTO dto)
        {
            if (id != dto.Id)
                return BadRequest("ID mismatch");
            //var dob = DateTime.TryParse(dto.DOB, out var parsedDob) ? parsedDob : (DateTime?)null;
            //var doj = DateTime.TryParse(dto.DOJ, out var parsedDoj) ? parsedDoj : (DateTime?)null;

            var cleanedDob = dto.DOB?.Trim('"');
            var cleanedDoj = dto.DOJ?.Trim('"');

            var dob = DateTime.TryParseExact(
                cleanedDob,
                "yyyy-MM-ddTHH:mm:ss.fffZ",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var parsedDob) ? parsedDob : (DateTime?)null;

            var doj = DateTime.TryParseExact(
                cleanedDoj,
                "yyyy-MM-ddTHH:mm:ss.fffZ",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var parsedDoj) ? parsedDoj : (DateTime?)null;

            var employee = MapToUpdateEmployee(dto, dob, doj); // You already have this mapper
            var updated = await _service.UpdateAsync(employee);
            return Ok();
        }


        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var ok = await _service.DeleteAsync(id);
            if (!ok) return NotFound();
            return Ok();
        }

        [HttpPatch("{id}/deactivate")]
        public async Task<IActionResult> Deactivate(int id)
        {
            var ok = await _service.DeactivateAsync(id);
            if (!ok) return NotFound();
            return Ok();
        }

        [HttpPost("AddExistingEmployee")]
        public async Task<ActionResult<Employee>> AddExistingEmployee([FromBody] ExistingEmployeeDTO employeeDto)
        {
            var employee = MapToExistingEmployee(employeeDto, null, null);
            var created = await _service.AddExistingEmployee(employee);
            return Ok();
        }

        [HttpPost("UploadAttachemnt")]
        [Consumes("multipart/form-data")]
        public Task<ApiResult<string>> UploadAttachemnt([FromForm] EmpUploadAttchmentDTO employee)
        {
            var result = _service.UploadAttachemnt(employee);
            return result;
        }
        
        [HttpPost("RemoveRenewableEmployeeAttachemnt")]
        [Consumes("multipart/form-data")]
        public Task<ApiResult<string>> RemoveRenewableEmployeeAttachemnt([FromForm] EmpUploadAttchmentDTO employee)
        {
            var result = _service.RemoveRenewableEmployeeAttachemnt(employee);
            return result;
        }


        [HttpPost("UploadProfileImages")]
        [Consumes("multipart/form-data")]
        public Task<ApiResult<string>> UploadProfileImages([FromForm] EmpProfileImagesDTO employee)
        {
            var result = _service.UploadProfileImages(employee);
            return result;
        }



        [HttpGet("DownloadAllAttachments/{empCode}")]
        public async Task<IActionResult> DownloadAllAttachments(string empCode)
        {
            try
            {
                var employee = await _context.Employees
                    .Include(e => e.EmployeeDocuments.Where(d => d.IsActive == true))
                    .FirstOrDefaultAsync(e => e.EmpCode == empCode && e.IsActive == true);

                if (employee == null)
                    return NotFound($"No employee found with EmpCode: {empCode?.Trim()}");

                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

                var filePaths = new List<string?>()
                {
                employee.ImagePath,
                employee.ResumePath,
                employee.AadhaarPath,
                employee.PanPath,
                employee.HigherQualificationDocPath,
                employee.PoliceVerificationDocPath,
                employee.PassportDocPath
                }
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => Path.Combine(webRoot, p!))
                .ToList();

                filePaths.AddRange(employee.EmployeeDocuments
                    .Where(d => !string.IsNullOrWhiteSpace(d.FilePath))
                    .Select(d => Path.Combine(webRoot, d.FilePath)));

                if (!filePaths.Any(System.IO.File.Exists))
                    return BadRequest("No valid files found to download.");

                var memoryStream = new MemoryStream();

                using (var zip = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
                {
                    foreach (var filePath in filePaths.Distinct())
                    {
                        if (!System.IO.File.Exists(filePath)) continue;

                        var fileName = Path.GetFileName(filePath);
                        zip.CreateEntryFromFile(filePath, fileName);
                    }
                }

                memoryStream.Position = 0; // rewind stream before returning

                var zipFileName = $"{empCode?.Trim()}_attachments_{DateTime.Now:yyyyMMdd_HHmmss}.zip";

                return File(memoryStream, "application/zip", zipFileName);
            }
            catch (Exception ex)
            {
                // Log exception (ex) here if you have a logger
                return StatusCode(500, "Internal server error occurred while preparing the download.");
            }
        }


        //for downloading profile images as zip for face recognition based attendance
        [HttpGet("DownloadProfileImages/{empCode}")]
        public async Task<IActionResult> DownloadProfileImages(string empCode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(empCode))
                    return BadRequest("Employee code is required.");

                var employee = await _context.Employees
                    .Where(e => e.EmpCode == empCode.Trim() && e.IsActive == true)
                    .FirstOrDefaultAsync();

                if (employee == null)
                    return NotFound($"No employee found with EmpCode: {empCode?.Trim()}");

                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

                // Folder: wwwroot/employee-attachments/EMP001/ProfileAttendanceImages
                var profileFolder = Path.Combine(webRoot, "employee-attachments", employee.EmpCode, "ProfileAttendanceImages");

                if (!Directory.Exists(profileFolder))
                    return NotFound("ProfileAttendanceImages folder does not exist for this employee.");

                // Get all image files
                var imageFiles = Directory.GetFiles(profileFolder)
                                          .Where(f => f != null && System.IO.File.Exists(f))
                                          .ToList();

                if (!imageFiles.Any())
                    return BadRequest("No profile images found to download.");

                var memoryStream = new MemoryStream();

                using (var zip = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
                {
                    foreach (var file in imageFiles)
                    {
                        var entryName = Path.GetFileName(file);
                        zip.CreateEntryFromFile(file, entryName);
                    }
                }

                memoryStream.Position = 0;

                var zipFileName = $"{empCode.Trim()}_ProfileImages_{DateTime.Now:yyyyMMdd_HHmmss}.zip";

                return File(memoryStream, "application/zip", zipFileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Internal server error occurred while generating image zip.");
            }
        }

        [HttpGet("GetProfileImageUrls/{empCode}")]
        public async Task<IActionResult> GetProfileImageUrls(string empCode)
        {
            var employee = await _context.Employees
                .Where(e => e.EmpCode == empCode && e.IsActive == true)
                .FirstOrDefaultAsync();

            if (employee == null)
                return NotFound($"Employee {empCode} not found.");

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var profileFolder = Path.Combine(webRoot, "employee-attachments", employee.EmpCode, "ProfileAttendanceImages");

            if (!Directory.Exists(profileFolder))
                return NotFound("Profile images folder not found.");

            // Build URLs for Python to download
            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            var urls = Directory.GetFiles(profileFolder)
                .Select(f => $"{baseUrl}/employee-attachments/{employee.EmpCode}/ProfileAttendanceImages/{Path.GetFileName(f)}")
                .ToList();

            return Ok(urls);
        }

        #region Attendance

        [HttpGet("GetAttendanceDataByDate")]
        public async Task<IActionResult> GetAttendanceDataByDate([FromQuery] string date)
        {
            if (string.IsNullOrWhiteSpace(date))
                return BadRequest("Date is required.");

            if (!DateTime.TryParse(date, out var parsedDate))
                return BadRequest("Invalid date format.");
          
            var data = await _service.GetAttendanceDataByDateAsync(parsedDate);

            if (data == null)
                return Ok(new { exists = false });

            return Ok(new { exists = true, data });
        }

        [HttpGet("GetAttendanceData")]
        public async Task<IActionResult> GetAttendanceData()
        {
            var data = await _service.GetAttendanceDataAsync();
            return Ok(data);
        }

        public class EmployeeAttendanceRequest
        {
            public string? EmpCode { get; set; }
            public int? Year { get; set; }
        }
        [HttpPost("GetEmployeeAttendanceData")]
        public async Task<IActionResult> GetEmployeeAttendanceData(
    [FromBody] EmployeeAttendanceRequest request)
        {
            var data = await _service.GetEmployeeAttendanceDataAsync(
                request.EmpCode,
                request.Year
            );

            return Ok(data);
        }


        //[HttpPost("GetEmployeeAttendanceData")]
        //public async Task<IActionResult> GetEmployeeAttendanceData([FromBody] string? EmpCode ,int? year)
        //{
        //    var data = await _service.GetEmployeeAttendanceDataAsync(EmpCode, year);
        //    return Ok(data);
        //}


        [HttpGet("GetAttendanceList")]
        public async Task<IActionResult> GetAttendanceList([FromQuery] string empCode)
        {
            var data = await _service.GetAttendanceListAsync(empCode);
            return Ok(data);
        }

        //[Authorize(Policy = "RequireEmployeeRole")]
        [HttpPost("SubmitDailyAttendance")]
        public async Task<IActionResult> SubmitDailyAttendance([FromBody] List<AttendanceDailyModel> attendanceModels, [FromQuery] double userLat, [FromQuery] double userLon)
        {
            var result = await _service.SubmitDailyAttendanceAsync(attendanceModels, userLat, userLon);
            return Ok(result);
        }

        [HttpPost("UpdateSubmittedAttendance")]
        public async Task<IActionResult> UpdateSubmittedAttendance([FromBody] List<AttendanceDailyModel> attendanceModels,[FromQuery] string empCode)
        {
            var result = await _service.UpdateSubmittedAttendanceAsync(attendanceModels, empCode);           
            return Ok(result);
         
        }
        #endregion

        #region employee Profile
        [HttpPut("ApproveEmployeeProfile/{id}")]
        public async Task<IActionResult> ApproveEmployeeProfile(int id, [FromBody] EmployeeApproveProfileDTO employee)
        {
            if (id != employee.Id)
                return BadRequest("ID mismatch");

            var res = await _service.ApproveEmeployeeprofileAsync(employee);
            return Ok(res);
        }


        #endregion



        #region Leave Management

        [HttpGet("GetEmployeeLeaveData")]
        public async Task<ActionResult<EmployeeDTO>> GetEmployeeLeaveData(string userCode)
        {
            var emp = await _service.GetEmployeeLeaveData(userCode);
            if (emp == null) return NotFound();
            return Ok(emp);
        }

        #endregion

        #region private methods
        private Employee MapToEmployee(EmployeeDTO dto, DateTime? dob, DateTime? doj)
        {
            return new Employee
            {
                SalMasterId = dto.SalMasterId,
                EmpCode = dto.EmpCode,
                EmpName = dto.EmpName,
                Gender = dto.Gender,
                DOB = dob,
                Mobile_No = dto.Mobile_No,
                Email = dto.Email,
                DOJ = doj,
                Qualification = dto.Qualification,
                Designation = dto.Designation,
                PAN = dto.PANNo,
                AadhaarNo = dto.AadhaarNo,
                PFInd = dto.PFInd,
                PFNo = dto.PFNo,
                UAN = dto.UAN,
                ESIInd = dto.ESIInd,
                ESINo = dto.ESINo,
                LeaveInd = dto.LeaveInd,
                BonusInd = dto.BonusInd,
                GrossSalary = dto.GrossSalary,
                ClientId = dto.ClientId,
                CompanyId = dto.CompanyId,
                DeptId = dto.DeptId,
                Dept = dto.Dept,
                FathersName = dto.FathersName,
                Com_perc_type = dto.Com_perc_type,
                Com_perc = dto.Com_perc,
                Head = dto.Head,
                BloodGroup = dto.BloodGroup,
                CreatedBy = dto.CreatedBy,
                CreatedDate = dto.CreatedDate ?? DateTime.Now,
                UpdatedBy = dto.UpdatedBy,
                UpdatedDate = dto.UpdatedDate,
                IsActive = dto.IsActive,

                IsLeaveApplicable = dto.IsLeaveApplicable,
                IsPLApplicable = dto.IsPLApplicable,
                IsCLApplicable = dto.IsCLApplicable,
                IsFLApplicable = dto.IsFLApplicable,
                IsInsuranceApplicable = dto.IsInsuranceApplicable,
                InsuranceNo = dto.InsuranceNo,
                InsuranceDocPath = dto.InsuranceDocPath,
                EmployeeType = dto.EmployeeType,
                PermanentAddress = dto.PermanentAddress,
                LocalAddress = dto.LocalAddress,
                EmployeeBanks = dto.EmployeeBanks?.Select(b => new EmployeeBank
                {
                    ACNo = b.AccountNumber,
                    Bank = b.BankName,
                    IFSC = b.IFSC,
                    Branch = b.Branch,
                    IsActive = b.IsActive,
                    CreatedBy = dto.CreatedBy,
                    CreatedDate = dto.CreatedDate ?? DateTime.Now,
                }).ToList()
            };
        }

        private Employee MapToExistingEmployee(ExistingEmployeeDTO dto, DateTime? dob, DateTime? doj)
        {
            return new Employee
            {
                Id = dto.Id,
                EmpCode = dto.EmpCode,
                EmpName = dto.EmpName,
                Email = dto.Email,

            };
        }

        private Employee MapToUpdateEmployee(EmployeeUpdateDTO dto, DateTime? dob, DateTime? doj)
        {
            return new Employee
            {
                Id = (int)dto.Id,
                SalMasterId = dto.SalMasterId,
                EmpCode = dto.EmpCode,
                EmpName = dto.EmpName,
                Gender = dto.Gender,
                DOB = dob,
                Mobile_No = dto.Mobile_No,
                Email = dto.Email,
                DOJ = doj,
                Qualification = dto.Qualification,
                Designation = dto.Designation,
                PAN = dto.PANNo,
                AadhaarNo = dto.AadhaarNo,
                PFInd = dto.PFInd,
                PFNo = dto.PFNo,
                UAN = dto.UAN,
                ESIInd = dto.ESIInd,
                ESINo = dto.ESINo,
                LeaveInd = dto.LeaveInd,
                BonusInd = dto.BonusInd,
                GrossSalary = dto.GrossSalary,
                ClientId = dto.ClientId,
                CompanyId = dto.CompanyId,
                DeptId = dto.DeptId,
                Dept = dto.Dept,
                FathersName = dto.FathersName,
                Com_perc_type = dto.Com_perc_type,
                Com_perc = dto.Com_perc,
                Head = dto.Head,
                BloodGroup = dto.BloodGroup,
                CreatedBy = dto.CreatedBy,
                CreatedDate = dto.CreatedDate ?? DateTime.Now,
                UpdatedBy = dto.UpdatedBy,
                UpdatedDate = dto.UpdatedDate,
                IsActive = dto.IsActive,
                IsLeaveApplicable = dto.IsLeaveApplicable,
                IsPLApplicable = dto.IsPLApplicable,
                IsCLApplicable = dto.IsCLApplicable,
                IsFLApplicable = dto.IsFLApplicable,
                IsInsuranceApplicable = dto.IsInsuranceApplicable,
                InsuranceNo = dto.InsuranceNo,
                InsuranceDocPath = dto.InsuranceDocPath,
                EmployeeType = dto.EmployeeType,
                PermanentAddress = dto.PermanentAddress,
                LocalAddress = dto.LocalAddress,
                CTCAmount = dto.CTCAmount,
                IsProTaxDeductionApplied = dto.IsProTaxDeductionApplied,
                StateCode = dto.StateCode,
                EmployeeBanks = dto.EmployeeBanks?.Select(b => new EmployeeBank
                {
                    ACNo = b.AccountNumber,
                    Bank = b.BankName,
                    IFSC = b.IFSC,
                    Branch = b.Branch,
                    IsActive = b.IsActive,
                    CreatedBy = dto.CreatedBy,
                    CreatedDate = dto.CreatedDate ?? DateTime.Now,
                }).ToList()
            };
        }

        #endregion
    }
}
