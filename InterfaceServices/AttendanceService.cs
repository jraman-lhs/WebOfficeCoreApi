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
            var query = await _context.EmployeeAttendances.Join(_context.Employees ,A =>A.EmpCode ,E => E.EmpCode, (A,E) => new {A,E})
                .Join(_context.Departments, A_E => A_E.E.DeptId, D => D.Id, (A_E, D) => new { A_E, D })
                .Where(w => w.A_E.A.IsActive == true && w.A_E.A.Year == year && w.A_E.A.Month == month && w.A_E.E.IsActive == true && w.D.Id == DeptId)
                       .        
                Select(s => new EmployeeAttendanceDTO()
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
                            //LeaveDays = s.L,
                            //LeaveDays = s.LeaveDays,
                            WorkDays = s.A_E.A.WorkDays,
                            //HalfDays = s.HalfDays,
                            CreatedBy = s.A_E.A.CreatedBy,
                            CreatedDate = s.A_E.A.CreatedDate,
                            UpdatedBy = s.A_E.A.UpdatedBy,
                            UpdatedDate = s.A_E.A.UpdatedDate,
                            IsActive = s.A_E.A.IsActive
                        }).ToListAsync();

            apiResult.IsSuccessful = query.Any();
            apiResult.Message = query.Any() ? "Success" : "No data found";
            apiResult.Data = query;

            return apiResult;

        }
    }
}
