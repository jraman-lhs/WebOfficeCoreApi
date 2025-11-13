using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.InkML;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.TableModel;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class AppService : IAppServices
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
        public AppService(ApplicationDbContext context,
                                   ILogger<EmployeeService> logger,
                                   UserManager<ApplicationUser> userManager,
                                   RoleManager<IdentityRole> roleManager,
                                   IHttpContextAccessor httpContextAccessor,
                                   IWebHostEnvironment env,
                                   ICurrentUserService appUserService,
                                   IEmailService emailService,
                                   IConfiguration configuration)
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

        public async Task<ApiResult<List<EmployeeLeaveDTO>>> GetLeaveTypeAsync(string empCode = null)
        {
            try
            {
                var apiResult = new ApiResult<List<EmployeeLeaveDTO>>();
                var userID = _appUserService.UserId;

                if (string.IsNullOrEmpty(empCode))
                {
                    empCode = _context.Users
                               .Where(u => u.Id == userID)
                               .Select(u => u.EmpCode)
                               .FirstOrDefault();
                }
                else
                {
                    empCode = empCode.Trim();
                }

                if (empCode == null)
                {
                    apiResult.IsSuccessful = false;
                    apiResult.Message = "Employee code not found!";
                    apiResult.Data = new List<EmployeeLeaveDTO>();
                    return apiResult;
                }

                // 2️⃣ Get employee
                var employee = await _context.Employees
                    .Where(e => e.EmpCode == empCode && e.IsActive == true)
                    .FirstOrDefaultAsync();

                if (employee == null)
                {
                    apiResult.IsSuccessful = false;
                    apiResult.Message = "Employee not found!";
                    apiResult.Data = new List<EmployeeLeaveDTO>();
                    return apiResult;
                }

                // 3️⃣ Get active leave types
                var leaveTypes = await _context.LeaveTypeMasters
                    .Where(l => l.IsActive)
                    .OrderBy(l => l.Name)
                    .ToListAsync();

                var currentMonth = DateTime.Now.Month; // 1-12

                // 4️⃣ Map leave codes to employee remaining leave dynamically
                var leaveMapping = new Dictionary<string, decimal?>
            {
                { "PL", employee.RemainingPaidLeave },
                { "CL", employee.RemainingCasualLeave },
                { "FL", employee.RemainingFestivalLeave }
                // Add more if needed
            };

                // 5️⃣ Helper: calculate eligible
                decimal CalculateEligible(decimal totalYearlyLeave, decimal? remaining)
                {
                    decimal perMonth = totalYearlyLeave / 12m;
                    decimal accrued = perMonth * currentMonth;
                    decimal eligible = accrued - ((totalYearlyLeave - (remaining ?? 0)));
                    return eligible < 0 ? 0 : Math.Round(eligible, 2);
                }

                // 6️⃣ Map leave types to DTO, only include eligible leaves
                var result = leaveTypes
                    .Where(lt =>
                    {
                        // Check employee eligibility for this leave type
                        return (lt.Code == "PL" && employee.IsPLApplicable == true)
                            || (lt.Code == "CL" && employee.IsCLApplicable == true)
                            || (lt.Code == "FL" && employee.IsFLApplicable == true)
                            // add more leave codes here if needed
                            ;
                    })
                    .Select(lt =>
                    {
                        decimal remaining = leaveMapping.ContainsKey(lt.Code) ? leaveMapping[lt.Code] ?? 0 : 0;
                        decimal eligible = CalculateEligible((decimal)lt.TotalNoOfLeave, remaining);
                        decimal taken = (decimal)lt.TotalNoOfLeave - remaining;

                        return new EmployeeLeaveDTO
                        {
                            Id = lt.Id,
                            Text = lt.Name,
                            Value = lt.Code,
                            EmpCode = employee.EmpCode,
                            EmpName = employee.EmpName,
                            IsProfileCompleted = employee.IsProfileCompleted,
                            IsProfileApproved = employee.IsProfileApproved,
                            IsLeaveApplicable = employee.IsLeaveApplicable,
                            IsPLApplicable = employee.IsPLApplicable,
                            IsCLApplicable = employee.IsCLApplicable,
                            IsFLApplicable = employee.IsFLApplicable,

                            RemainingCount = remaining,
                            TakenCount = taken,
                            EligibleCount = eligible
                        };
                    })
                    .ToList();

                apiResult.IsSuccessful = result.Count > 0;
                apiResult.Message = result.Count > 0 ? "Success" : "No eligible leave types found";
                apiResult.Data = result;
                return apiResult;
            }
            catch (Exception ex)
            {
                return null;
            }
        }



        public async Task<ApiResult<List<CustomSelectListItem>>> GetEmployeeCodeListAsync(int? DeptId, string month, int? year)
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            if (year == null || year == 0)
            {
                year = DateTime.Now.Year;
            }

            // Fetch base query
            var query = _context.Employees.Where(w => w.IsActive == true);

            // Apply department filter if DeptId is not null or empty
            if (DeptId > 0)
            {
                query = query.Where(e => e.DeptId == DeptId);
            }

            // If month is null or empty, default to current month's full name
            if (string.IsNullOrWhiteSpace(month))
            {
                month = DateTime.Now.ToString("MMMM").ToLower();
            }


            // Project to CustomSelectListItem
            var employeeList = await query.Select(s => new CustomSelectListItem
            {
                Text = s.EmpName + " (" + s.EmpCode + ")" + "(P-day:" + _context.EmployeeAttendances.Where(w => w.IsActive && w.EmpCode == s.EmpCode && w.Month.ToLower() == month.ToLower() && w.Year == year).Select(p => p.PrsDays).FirstOrDefault() + " )",
                Value = s.EmpCode,
                CustomText = s.EmpName
            }).OrderBy(o => o.CustomText).ToListAsync();

            // Build response
            apiResult.IsSuccessful = employeeList.Any();
            apiResult.Message = employeeList.Any() ? "Success" : "No data found";
            apiResult.Data = employeeList;

            return apiResult;
        }


        public async Task<ApiResult<List<CustomSelectListItem>>> GetEmployeeListAsync(int? DeptId)
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            var query = _context.Employees.Where(w => w.IsActive == true);

            // Apply department filter if DeptId is not null or empty
            if (DeptId > 0)
            {
                query = query.Where(e => e.DeptId == DeptId);
            }
          
            // Project to CustomSelectListItem
            var employeeList = await query.Select(s => new CustomSelectListItem
            {
                Text = s.EmpName + " (" + s.EmpCode + ")",
                Value = s.Id.ToString(),
                CustomText = s.EmpCode
            }).OrderBy(o => o.CustomText).ToListAsync();

            // Build response
            apiResult.IsSuccessful = employeeList.Any();
            apiResult.Message = employeeList.Any() ? "Success" : "No data found";
            apiResult.Data = employeeList;

            return apiResult;
        }

        public async Task<ApiResult<List<CustomSelectListItem>>> GetDepartmentAsync()
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();
            var departments = await _context.Departments
                .Where(e => e.IsActive)
                .Select(g => new CustomSelectListItem
                {
                    Text = g.DeptName,
                    Value = g.Id.ToString(),
                    CustomText = g.DeptName + " (" + g.DeptCode + ")"
                })
                .OrderBy(d => d.Text)
                .ToListAsync();

            if (departments.Any())
            {
                // ✅ Add default "All" option at the top
                departments.Insert(0, new CustomSelectListItem
                {
                    Text = "-- Select department --",
                    Value = "",
                    CustomText = "-- Select department --"
                });

                departments.Insert(1, new CustomSelectListItem
                {
                    Text = "All",
                    Value = "0",
                    CustomText = "All"
                });
            }
         
            apiResult.IsSuccessful = departments.Any();
            apiResult.Message = departments.Any() ? "Success" : "No data found";
            apiResult.Data = departments;
            return apiResult;

        }

        public async Task<ApiResult<List<SelectListItem>>> SelectListEmployees()
        {
            var apiResult = new ApiResult<List<SelectListItem>>();
            var Items = await _context.Employees.Where(e => e.IsActive == true).Select(s => new SelectListItem
            {
                Text = s.EmpName + " (" + s.EmpCode + ")",
                Value = s.Id.ToString()
            }).ToListAsync();

            Items.Insert(0, new SelectListItem { Text = "- Select -", Value = "" });
            apiResult.IsSuccessful = Items.Any();
            apiResult.Message = Items.Any() ? "Success" : "No data found";
            apiResult.Data = Items;
            return apiResult;
        }

        public async Task<ApiResult<List<SelectListItem>>> SelectListSalariesAsync()
        {
            var apiResult = new ApiResult<List<SelectListItem>>();

            var salTypes = await _context.SalaryMasters
                .Select(y => new
                {
                    y.Name,
                    y.Id,
                    y.Rate
                })
                .ToListAsync();

            var items = salTypes.Select(d => new SelectListItem
            {
                Text = $"{d.Name} ({d.Rate})",
                Value = d.Id.ToString()
            }).ToList();

            apiResult.IsSuccessful = items.Any();
            apiResult.Message = items.Any() ? "Success" : "No data found";
            apiResult.Data = items;

            return apiResult;
        }



        public async Task<ApiResult<List<SelectListItem>>> SelectListCompaniesAsync()
        {
            var apiResult = new ApiResult<List<SelectListItem>>();

            var companies = await _context.Companies
                .Select(c => new SelectListItem
                {
                    Value = c.CompanyId.ToString(),
                    Text = c.CompanyName
                })
                .ToListAsync();

            apiResult.IsSuccessful = companies.Any();
            apiResult.Message = companies.Any() ? "Success" : "No data found";
            apiResult.Data = companies;

            return apiResult;
        }

        public async Task<ApiResult<List<SelectListItem>>> SelectListClientsAsync()
        {
            var apiResult = new ApiResult<List<SelectListItem>>();

            var clients = await _context.Clients
                .Select(c => new SelectListItem
                {
                    Value = c.ClientId.ToString(),
                    Text = c.ClientName
                })
                .ToListAsync();

            apiResult.IsSuccessful = clients.Any();
            apiResult.Message = clients.Any() ? "Success" : "No data found";
            apiResult.Data = clients;

            return apiResult;
        }





        public async Task<ApiResult<List<CustomSelectListItem>>> GetSalaryMasterAsync()
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();
            var salary = await _context.SalaryMasters
                .Where(e => e.IsActive == true)
                .Select(g => new CustomSelectListItem
                {
                    Text = g.Name,
                    Value = g.Id.ToString(),
                    CustomText = g.Name + " (" + g.SalType + ")"
                })
                .OrderBy(d => d.Text)
                .ToListAsync();

            if (salary.Any())
            {
                // ✅ Add default "All" option at the top
                salary.Insert(0, new CustomSelectListItem
                {
                    Text = "-- Select salary master --",
                    Value = "",
                    CustomText = "-- Select salary master --"
                });

                salary.Insert(1, new CustomSelectListItem
                {
                    Text = "All",
                    Value = "0",
                    CustomText = "All"
                });
            }

            apiResult.IsSuccessful = salary.Any();
            apiResult.Message = salary.Any() ? "Success" : "No data found";
            apiResult.Data = salary;
            return apiResult;

        }



    }
}
