using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.ViewModel.ViewModel;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace LHS_WEB_API.InterfaceServices
{
    public class AttendanceService : IAttendanceService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeService> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _env;
        private readonly ICurrentUserService _appUserService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;       
        public AttendanceService(ApplicationDbContext context,
                                   ILogger<EmployeeService> logger,
                                   UserManager<ApplicationUser> userManager,
                                   RoleManager<IdentityRole> roleManager,
                                   IHttpContextAccessor httpContextAccessor,
                                   IWebHostEnvironment env,
                                   ICurrentUserService appUserService,
                                   IEmailService emailService,
                                   IConfiguration configuration                                 
                                   )
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
            _roleManager = roleManager;
            _httpContextAccessor = httpContextAccessor;
            _env = env;
            _appUserService = appUserService;
            _emailService = emailService;
            _configuration = configuration;           
        }


        public async Task<ApiResult<List<EmployeeAttendanceDTO>>> GetEmployeeMonthlyAttendanceAsync(int? DeptId, string month, int year)
        {
            var apiResult = new ApiResult<List<EmployeeAttendanceDTO>>();
            var userID = _appUserService.UserId;

            // Step 1: Get employees whose salary is already processed for this month/year
            //var processedEmpCodes = await _context.EmployeeSalaries
            //    .Where(s => s.SalMonth == month && s.SalYear == year && s.IsActive == true)
            //    .Select(s => s.EmpCode)
            //    .Distinct()
            //    .ToListAsync();


            var processedEmpCodes = await _context.EmployeeSalaries
              .Where(s => s.SalMonth == month && s.SalYear == year && s.IsActive == true)
              .Select(s => s.EmpId)
              .Distinct()
              .ToListAsync();

            // Step 2: Base query
            var queryBase = _context.EmployeeAttendances
                .Join(_context.Employees, A => A.EmpCode, E => E.EmpCode, (A, E) => new { A, E })
                .Join(_context.Departments, A_E => A_E.E.DeptId, D => D.Id, (A_E, D) => new { A_E, D })
                .Where(w =>
                    w.A_E.A.IsActive == true &&
                    w.A_E.A.Year == year &&
                    w.A_E.A.Month == month &&
                    w.A_E.E.IsActive == true &&
                    !processedEmpCodes.Contains(w.A_E.A.EmpId) // exclude already processed salary rows
                );

            // Step 3: Conditionally apply department filter only if DeptId is valid
            if (DeptId.HasValue && DeptId.Value > 0)
            {
                queryBase = queryBase.Where(w => w.D.Id == DeptId.Value);
            }

            // Step 4: Project to DTO
            var query = await queryBase
                .Select(s => new EmployeeAttendanceDTO()
                {
                    Id = s.A_E.A.Id,
                    EmpName = s.A_E.E.EmpName,
                    EmpId = s.A_E.E.Id,
                    EmpCode = s.A_E.A.EmpCode,
                    Month = s.A_E.A.Month,
                    Year = s.A_E.A.Year,
                    PrsDays = s.A_E.A.PrsDays,
                    AbsDays = s.A_E.A.AbsDays,
                    OffDays = s.A_E.A.OffDays,
                    WorkDays = s.A_E.A.WorkDays,
                    CreatedBy = s.A_E.A.CreatedBy,
                    CreatedDate = s.A_E.A.CreatedDate,
                    UpdatedBy = s.A_E.A.UpdatedBy,
                    UpdatedDate = s.A_E.A.UpdatedDate,
                    IsActive = s.A_E.A.IsActive,
                })
                .ToListAsync();

            // Step 5: Return result
            apiResult.IsSuccessful = query.Any();
            apiResult.Message = query.Any() ? "Success" : "No data found";
            apiResult.Data = query;

            return apiResult;
        }


        //public async Task<ApiResult<List<EmployeeAttendanceDTO>>> GetEmployeeMonthlyAttendanceAsync(int? DeptId, string month, int year)
        //{
        //    var apiResult = new ApiResult<List<EmployeeAttendanceDTO>>();
        //    var userID = _appUserService.UserId;

        //    // Get EmpCodes (or EmpIds) whose salary is already processed for this month/year
        //    var processedEmpCodes = await _context.EmployeeSalaries
        //        .Where(s => s.SalMonth == month && s.SalYear == year)
        //        .Select(s => s.EmpCode)
        //        .Distinct()
        //        .ToListAsync();

        //    var query = await _context.EmployeeAttendances
        //        .Join(_context.Employees, A => A.EmpCode, E => E.EmpCode, (A, E) => new { A, E })
        //        .Join(_context.Departments, A_E => A_E.E.DeptId, D => D.Id, (A_E, D) => new { A_E, D })
        //        .Where(w =>
        //            w.A_E.A.IsActive == true &&
        //            w.A_E.A.Year == year &&
        //            w.A_E.A.Month == month &&
        //            w.A_E.E.IsActive == true &&
        //            w.D.Id == DeptId &&
        //            !processedEmpCodes.Contains(w.A_E.A.EmpCode) // 👈 exclude already processed salary rows
        //        )
        //        .Select(s => new EmployeeAttendanceDTO()
        //        {
        //            Id = s.A_E.A.Id,
        //            EmpName = s.A_E.E.EmpName,
        //            EmpId = s.A_E.E.Id,
        //            EmpCode = s.A_E.A.EmpCode,
        //            Month = s.A_E.A.Month,
        //            Year = s.A_E.A.Year,
        //            PrsDays = s.A_E.A.PrsDays,
        //            AbsDays = s.A_E.A.AbsDays,
        //            OffDays = s.A_E.A.OffDays,
        //            WorkDays = s.A_E.A.WorkDays,
        //            CreatedBy = s.A_E.A.CreatedBy,
        //            CreatedDate = s.A_E.A.CreatedDate,
        //            UpdatedBy = s.A_E.A.UpdatedBy,
        //            UpdatedDate = s.A_E.A.UpdatedDate,
        //            IsActive = s.A_E.A.IsActive,
        //        })
        //        .ToListAsync();

        //    apiResult.IsSuccessful = query.Any();
        //    apiResult.Message = query.Any() ? "Success" : "No data found";
        //    apiResult.Data = query;

        //    return apiResult;
        //}


        public async Task<EmployeeAttendancePDFDTO> GetEmployeeAttendanceReportAsync(string empCode, string month, int year)
        {
            var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode.Trim() == empCode.Trim());
            var dept = await _context.Departments.FirstOrDefaultAsync(d => d.Id == emp.DeptId && d.IsActive);

            var attendances = await _context.EmployeeAttendanceDaily
                .Where(a => a.IsActive && a.EmpCode == empCode && a.AttendanceDate.Month == DateTime.ParseExact(month, "MMMM", null).Month && a.AttendanceDate.Year == year)
                .OrderBy(a => a.AttendanceDate)
                .ToListAsync();

            var dto = new EmployeeAttendancePDFDTO
            {
                EmpName = emp.EmpName,
                EmpCode = emp.EmpCode,
                Department = dept.DeptName,
                Month = month,
                Year = year,
                AttendanceDays = attendances.Select(a => new AttendanceDayDTO
                {
                   // Day = a.AttendanceDate.Day,
                    AttendanceDate = a.AttendanceDate,
                    Status = a.AttendanceStatus,
                    Shift = a.Shift,
                    InTime = a.InTime,
                    OutTime = a.OutTime,
                    Remarks = a.InRemarks
           + ((!string.IsNullOrEmpty(a.InRemarks) && !string.IsNullOrEmpty(a.OutRemarks))
                ? " || "
                : "")
           + a.OutRemarks

                }).ToList(),
                TotalPresent = attendances.Count(a => a.AttendanceStatus == "Present"),
                TotalAbsent = attendances.Count(a => a.AttendanceStatus == "Absent"),
                TotalLeave = attendances.Count(a => a.AttendanceStatus == "Leave"),
                TotalOff = attendances.Count(a => a.AttendanceStatus == "Off"),
                TotalWorkingDays = (decimal)_context.EmployeeAttendances
                                    .Where(ea => ea.EmpCode == empCode && ea.Month == month && ea.Year == year)
                                    .Select(ea => ea.WorkDays)
                                    .FirstOrDefault()
            };

            return dto;
        }
    }
}
