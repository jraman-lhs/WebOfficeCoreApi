using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.TableModel;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Ocsp;
using System.Globalization;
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

        public async Task<ApiResult<List<EmployeeLeaveDTO>>> GetLeaveTypeAsync(string empCode = null,string month = null ,int year = 0)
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

                if (month == null || month == "")
                {
                    month = DateTime.Now.ToString("MMMM");
                }

                if(year == 0)
                {
                    year = DateTime.Now.Year;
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

                int iMonth = DateTime.ParseExact(month, "MMMM", CultureInfo.CurrentCulture).Month;
                int selectedMonth = iMonth;

                // YTD accumulators
                decimal totalPresentYTD = 0;
                decimal totalWorkDaysYTD = 0;

                for (int m = 1; m <= selectedMonth; m++)
                {
                    int daysInMonthLoop = DateTime.DaysInMonth(year, m);

                    // Get attendance for this month
                    var monthAttendance = _context.EmployeeAttendanceDaily
                        .Where(d => d.EmpCode == empCode &&
                                    d.AttendanceDate.Month == m &&
                                    d.AttendanceDate.Year == year &&
                                    d.IsActive)
                        .ToList();

                    // Count week-offs for this month
                    int weekOffsLoop = 0;

                    //// Fetch all active week-off days for this employee (stored as numbers)
                    var wodNumbers = _context.EmployeeWODMasters
                        .Where(x => x.EmpId == employee.Id && x.IsActive)
                        .Select(x => x.WODNo)
                        .ToList();

                    for (int d = 1; d <= daysInMonthLoop; d++)
                    {
                        var dt = new DateTime(year, m, d);
                        if (wodNumbers.Contains((int)dt.DayOfWeek))
                            weekOffsLoop++;
                    }

                    decimal expectedWorkDays = daysInMonthLoop - weekOffsLoop;

                    decimal prs = monthAttendance.Count(a => a.AttendanceStatus == "Present")
                                  + (monthAttendance.Count(a => a.AttendanceStatus == "HalfDay") * 0.5m);

                    int nhPrs = monthAttendance.Count(a => a.AttendanceStatus == "NH/P");
                    int nhAbs = monthAttendance.Count(a => a.AttendanceStatus == "NH/A");

                    expectedWorkDays -= (nhPrs + nhAbs);

                    totalPresentYTD += (prs + nhPrs);
                    totalWorkDaysYTD += expectedWorkDays;
                }



                decimal CalculateEligible(decimal totalYearlyLeave, decimal? remaining)
                {
                    decimal perMonthLeave = totalYearlyLeave / 12m;

                    // YTD presence ratio
                    decimal presentRatio = totalWorkDaysYTD == 0 ? 0 : totalPresentYTD / totalWorkDaysYTD;

                    // Earned leave up to the selected month
                    decimal earned = perMonthLeave * currentMonth * presentRatio;

                    decimal taken = totalYearlyLeave - (remaining ?? 0);

                    decimal eligible = earned - taken;

                    return eligible < 0 ? 0 : Math.Round(eligible, 2);
                }



                // 5️⃣ Helper: calculate eligible
                //decimal CalculateEligible(decimal totalYearlyLeave, decimal? remaining)
                //{
                //    decimal perMonth = totalYearlyLeave / 12m;
                //    decimal accrued = perMonth * currentMonth;
                //    decimal eligible = accrued - ((totalYearlyLeave - (remaining ?? 0)));
                //    return eligible < 0 ? 0 : Math.Round(eligible, 2);
                //}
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
            if (string.IsNullOrWhiteSpace(month))
            {
                month = DateTime.Now.ToString("MMMM").ToLower();
            }
            // Parse month (string) to integer month number
            int monthNumber;
            if (!int.TryParse(month, out monthNumber))
            {
                // if month is text like "January", convert it
                monthNumber = DateTime.ParseExact(month, "MMMM", null).Month;
            }

            // Check if the request is for current payroll month
            //bool isCurrentPayrollMonth =
            //    monthNumber == DateTime.Now.Month &&
            //    year == DateTime.Now.Year;

            //// Base Query
            //IQueryable<Employee> query;

            //if (isCurrentPayrollMonth)
            //{               
            //    query = _context.Employees.Where(e => e.IsActive == true);
            //}
            //else
            //{
            //    // For past months: include employees active during that month
            //    var payrollMonthStart = new DateTime(year.Value, monthNumber, 1);
            //    var payrollMonthEnd = payrollMonthStart.AddMonths(1).AddDays(-1);

            //    query = _context.Employees.Where(e =>
            //        e.DOJ <= payrollMonthEnd &&                       // joined before month ended
            //        (e.DOE == null || e.DOE >= payrollMonthStart) // not exited before month started
            //    );
            //}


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


        public async Task<ApiResult<List<CustomSelectListItem>>> GetEmployeeIdListAsync(int? DeptId, string month, int? year)
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            if (year == null || year == 0)
            {
                year = DateTime.Now.Year;
            }
            if (string.IsNullOrWhiteSpace(month))
            {
                month = DateTime.Now.ToString("MMMM").ToLower();
            }
            // Parse month (string) to integer month number
            int monthNumber;
            if (!int.TryParse(month, out monthNumber))
            {
                // if month is text like "January", convert it
                monthNumber = DateTime.ParseExact(month, "MMMM", null).Month;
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
                Text = s.EmpName + " (" + s.EmpCode + ")" ,
                Value = s.Id.ToString(),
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


        public async Task<ApiResult<List<CustomSelectListItem>>> GetDepartmentByClientIdAsync(int? clientId = 0)
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            var query = _context.Departments
                .Where(d => d.IsActive);

            // ✅ Apply filter ONLY when clientId > 0
            if (clientId.HasValue && clientId > 0)
            {
                query = query.Where(d => d.ClientId == clientId);
            }

            var departments = await query
                .Select(d => new CustomSelectListItem
                {
                    Text = d.DeptName,
                    Value = d.Id.ToString(),
                    CustomText = $"{d.DeptName} ({d.DeptCode})"
                })
                .OrderBy(d => d.Text)
                .ToListAsync();

            // ✅ Add default options
            departments.Insert(0, new CustomSelectListItem
            {
                Text = "-- Select department --",
                Value = "",
                CustomText = "-- Select department --"
            });

            //departments.Insert(1, new CustomSelectListItem
            //{
            //    Text = "All",
            //    Value = "0",
            //    CustomText = "All"
            //});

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



        public async Task<ApiResult<List<CustomSelectListItem>>> GetCompanyListAsync()
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            var companies = await _context.CompanyMasters
                .Select(c => new CustomSelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                })
                .ToListAsync();

            apiResult.IsSuccessful = companies.Any();
            apiResult.Message = companies.Any() ? "Success" : "No data found";
            apiResult.Data = companies;

            return apiResult;
        }

        public async Task<ApiResult<List<CustomSelectListItem>>> GetClientListAsync()
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            var clients = await _context.ClientMasters
                .Select(c => new CustomSelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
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

        public async Task<ApiResult<List<CustomSelectListItem>>> GetOrderListAsync(int companyId ,int clientId ,int deptId)
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            var companies = await _context.Orders.Where(w => w.CompanyId == companyId && w.ClientId == clientId && w.DeptId == deptId)
                .Select(c => new CustomSelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.OrderNo,
                    CustomText = c.OrderType
                })
                .ToListAsync();

            apiResult.IsSuccessful = companies.Any();
            apiResult.Message = companies.Any() ? "Success" : "No data found";
            apiResult.Data = companies;

            return apiResult;
        }


        public async Task<ApiResult<List<OrderBillingDTO>>> GetOrderBillingNoListAsync(int? companyId, int? clientId, int? deptId)
        {
            var apiResult = new ApiResult<List<OrderBillingDTO>>();

            // Start with all active order billings
            var query = _context.OrderBillings.AsQueryable();

            // Apply filters conditionally
            if (companyId.HasValue)
                query = query.Where(w => w.CompanyId == companyId.Value);

            if (clientId.HasValue)
                query = query.Where(w => w.ClientId == clientId.Value);

            if (deptId.HasValue)
                query = query.Where(w => w.DeptId == deptId.Value);
            query = query.Where(w => w.IsActive == true && w.StatusCode != 103);
            // Project to SelectList
            var data = await query
                .Select(s => new OrderBillingDTO
                {
                    Id = s.Id,
                    BillNo = s.BillNo,
                    CompanyId = s.CompanyId,                
                    ClientId = s.ClientId,                
                    DeptId = s.DeptId,               
                    OrderId = s.OrderId,                             
                    BillDateFrom = s.BillDateFrom,
                    BillDateTo = s.BillDateTo,
                    BillDate = s.BillDate,
                    BillAmount = s.BillAmount,
                    GstAmount = s.GstAmount,
                    CGSTAmount = s.CGSTAmount,
                    SGSTAmount = s.SGSTAmount,
                    IGSTAmount = s.IGSTAmount,
                    CGSTPerc = s.CGSTPerc,
                    SGSTPerc = s.SGSTPerc,
                    IGSTPerc = s.IGSTPerc,
                    StatusCode = (int)s.StatusCode,
                    Status = _context.OrderBillingStatuss
                                .Where(st => st.CurrentStatusCode == s.StatusCode && st.IsActive == true)
                                .Select(st => st.Name)
                                .FirstOrDefault(),
                    TotalBillingAmount = s.TotalBillingAmount,
                    Remarks = s.Remarks,
                   
                }).OrderByDescending(o => o.BillNo)
                .ToListAsync();

            apiResult.IsSuccessful = data.Any();
            apiResult.Message = data.Any() ? "Success" : "No data found";
            apiResult.Data = data;

            return apiResult;
        }

        public async Task<ApiResult<List<CustomSelectListItem>>> GetOrderStatusListAsync()
        {
            var apiResult = new ApiResult<List<CustomSelectListItem>>();

            var companies = await _context.OrderBillingStatuss.Where(w => w.IsActive == true)
                .Select(c => new CustomSelectListItem
                {
                    Value = c.CurrentStatusCode.ToString(),
                    Text = c.Name + "("+ c.Description +")",
                    CustomText = c.Description
                })
                .ToListAsync();

            apiResult.IsSuccessful = companies.Any();
            apiResult.Message = companies.Any() ? "Success" : "No data found";
            apiResult.Data = companies;

            return apiResult;
        }



        //public async Task<ApiResult<List<DocumentMasterDTO>>> GetDocumentMasterListAsync(string empCode = null,int empId = 0)
        //{
        //    var apiResult = new ApiResult<List<DocumentMasterDTO>>();          
        //    var query = _context.DocumentMaster.AsQueryable();          
        //    query = query.Where(w => w.IsActive == true && w.HasExpiry == true);

        //    var data = await query
        //        .Select(s => new DocumentMasterDTO
        //        {
        //            Id = s.Id,
        //            DocDesc = s.DocDesc,
        //            IsActive = s.IsActive,
        //            Remarks = s.Remarks,
        //            DocumentName = s.DocumentName,
        //            DocumentCategory = s.DocumentCategory,
        //            ApplicableTo = s.ApplicableTo,
        //            HasExpiry = s.HasExpiry,
        //            ValidityType = s.ValidityType,
        //            ValidityPeriod = s.ValidityPeriod,
        //            GracePeriodDays = s.GracePeriodDays,
        //            ReminderBeforeDays = s.ReminderBeforeDays,
        //            CreatedBy = s.CreatedBy,
        //            CreatedDate = s.CreatedDate,
        //            UpdatedBy = s.UpdatedBy,
        //            UpdatedDate = s.UpdatedDate    
        //        }).OrderByDescending(o => o.Id)
        //        .ToListAsync();

        //    apiResult.IsSuccessful = data.Any();
        //    apiResult.Message = data.Any() ? "Success" : "No data found";
        //    apiResult.Data = data;

        //    return apiResult;
        //}



        public async Task<ApiResult<List<DocumentMasterDTO>>>
    GetDocumentMasterListAsync(string empCode = null, int empId = 0)
        {
            var apiResult = new ApiResult<List<DocumentMasterDTO>>();

            var query =
                from dm in _context.DocumentMaster
                join ed in _context.EmployeeDocuments
                    .Where(x =>
                        x.IsActive == true &&
                        (empId > 0 ? x.EmployeeId == empId : true) &&
                        (!string.IsNullOrEmpty(empCode) ? x.EmpCode == empCode : true)
                    )
                    on dm.Id equals ed.DocumentMasterId into empDocs
                from ed in empDocs.DefaultIfEmpty() // 👈 LEFT JOIN
                where dm.IsActive && dm.HasExpiry == true
                orderby dm.Id descending
                select new DocumentMasterDTO
                {
                    Id = dm.Id,
                    DocumentName = dm.DocumentName,
                    DocDesc = dm.DocDesc,
                    IsActive = dm.IsActive,
                    HasExpiry = dm.HasExpiry,
                    DocumentCategory = dm.DocumentCategory,
                    ApplicableTo = dm.ApplicableTo,
                    ValidityType = dm.ValidityType,
                    ValidityPeriod = dm.ValidityPeriod,
                    GracePeriodDays = dm.GracePeriodDays,
                    ReminderBeforeDays = dm.ReminderBeforeDays,

                    // 👇 Employee mapped data
                    IsApplicable = ed != null,
                    IssueDate = ed.IssueDate,
                    ExpiryDate = ed.ExpiryDate,
                    FilePath = ed.FilePath,
                    FileName = ed.FileName,
                    DocumentNo = ed.DocumentNo
                };

            var data = await query.ToListAsync();

            apiResult.IsSuccessful = data.Any();
            apiResult.Message = data.Any() ? "Success" : "No data found";
            apiResult.Data = data;

            return apiResult;
        }










    }
}
