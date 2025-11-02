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
        public async Task<ApiResult<List<EmployeeAttendanceDTO>>> GetEmployeeMonthlyAttendanceAsync(int? deptId, string month, int year)
        {
            var apiResult = new ApiResult<List<EmployeeAttendanceDTO>>();

            try
            {
                var userID = _appUserService.UserId;

                var query = await (
                    from att in _context.EmployeeAttendances
                    join emp in _context.Employees on att.EmpCode equals emp.EmpCode
                    join dept in _context.Departments on emp.DeptId equals dept.Id
                    // Left join salary (for filtering)
                    join sal in _context.EmployeeSalaries
                         on emp.EmpCode equals sal.EmpCode into salaryGroup
                    from sal in salaryGroup.DefaultIfEmpty()
                    where att.IsActive == true
                          && emp.IsActive == true
                          && dept.IsActive
                          && att.Month == month
                          && att.Year == year
                          && (deptId == null || emp.DeptId == deptId)
                          // ✅ Only exclude if salary exists for SAME month/year AND active
                          && (sal != null && sal.SalMonth == month && sal.SalYear == year && sal.IsActive == false)
                    select new EmployeeAttendanceDTO
                    {
                        EmpId = emp.Id,
                        EmpCode = emp.EmpCode,
                        EmpName = emp.EmpName,
                        Department = dept.DeptName,
                        Month = att.Month,
                        Year = att.Year,
                        PrsDays = att.PrsDays,
                        AbsDays = att.AbsDays,
                        WorkDays = att.WorkDays,
                        OffDays = att.OffDays,
                       // LeaveDays = att.LeaveDays,
                        IsChecked = false,
                        IsActive = (bool)emp.IsActive
                    }
                ).OrderBy(e => e.EmpName)
                .ToListAsync();

                apiResult.Data = query;
                apiResult.IsSuccessful = apiResult.Data.Count > 0? true :false;
                apiResult.Message = query.Any()
                    ? "Employee attendance fetched successfully."
                    : "No records found or attendance not submitted for selected month and year.";
            }
            catch (Exception ex)
            {
                apiResult.IsSuccessful = false;
                apiResult.Message = $"Error: {ex.Message}";
            }

            return apiResult;
        }


        public async Task<EmployeeAttendancePDFDTO> GetEmployeeAttendanceReportAsync(string empCode, string month, int year)
        {
            var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode.Trim() == empCode.Trim());
            var dept = await _context.Departments.FirstOrDefaultAsync(d => d.Id == emp.DeptId);

            var attendances = await _context.EmployeeAttendanceDaily
                .Where(a => a.EmpCode == empCode && a.AttendanceDate.Month == DateTime.ParseExact(month, "MMMM", null).Month && a.AttendanceDate.Year == year)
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
                TotalWorkingDays = (decimal)_context.EmployeeAttendances
                                    .Where(ea => ea.EmpCode == empCode && ea.Month == month && ea.Year == year)
                                    .Select(ea => ea.WorkDays)
                                    .FirstOrDefault()
            };

            return dto;
        }
    }
}
