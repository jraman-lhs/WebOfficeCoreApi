using DocumentFormat.OpenXml.Bibliography;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class SpecialAllowanceService : ISpecialAllowanceService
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
        public SpecialAllowanceService(ApplicationDbContext context,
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

        public async Task<ApiResult<PagedResult<SalarySpecialAllowanceDTO>>> GetSalaryAllowancesListAsync(int? deptId, string month, int year, int pageNumber, int pageSize, string? searchEmpName, string? searchEmpCode, string? searchDesignation)
        {
            var apiResult = new ApiResult<PagedResult<SalarySpecialAllowanceDTO>>();
            var query = _context.SalarySpecialAllowances
                .Join(_context.Employees,
                      es => es.EmpId,
                      e => e.Id,
                      (es, e) => new { es, e })
                .Where(a => a.es.IsActive == true && a.e.IsActive == true &&
                            a.es.Month.ToLower() == month.ToLower() &&
                            a.es.Year == year);

            if (deptId > 0)
                query = query.Where(w => w.e.DeptId == deptId);

            // 🔍 Apply search filters
            if (!string.IsNullOrEmpty(searchEmpName))
                query = query.Where(w => w.e.EmpName.Contains(searchEmpName));
            if (!string.IsNullOrEmpty(searchEmpCode))
                query = query.Where(w => w.e.EmpCode.Contains(searchEmpCode));
            if (!string.IsNullOrEmpty(searchDesignation))
                query = query.Where(w => w.e.Designation.Contains(searchDesignation));

            var totalRecords = await query.CountAsync();

            var data = await query
                .OrderBy(w => w.e.EmpName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new SalarySpecialAllowanceDTO
                {
                    Id = s.es.Id,
                    EmpId = s.e.Id,
                    EmpName = s.e.EmpName,
                    EmpCode = s.e.EmpCode,
                    Designation = s.e.Designation,
                    Month = s.es.Month,
                    Year = s.es.Year,
                    Amount = s.es.Amount,
                    Remarks = s.es.Remarks,
                    CreatedBy = _context.Users.Where(w => w.Id == s.es.CreatedBy).Select(n => n.FirstName).FirstOrDefault(),
                    CreatedDate = s.es.CreatedDate,
                    UpdatedBy = _context.Users.Where(w => w.Id == s.es.UpdatedBy).Select(n => n.FirstName).FirstOrDefault(),
                    UpdatedDate = s.es.UpdatedDate,
                    IsActive = s.es.IsActive
                })
                .ToListAsync();

            apiResult.Data = new PagedResult<SalarySpecialAllowanceDTO>
            {
                Items = data,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalRecords = totalRecords
            };

            apiResult.IsSuccessful = apiResult.Data.Items.Count() > 0 ? true : false;
            apiResult.Message = apiResult.IsSuccessful == true ? "Success" : "No Data found.";
            return apiResult;
        }

        public async Task<ApiResult> AddSpecialAllowanceAsync(List<SalarySpecialAllowanceDTO> models)
        {
            var result = new ApiResult();

            if (models == null || !models.Any())
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }
            int addedCount = 0;
            int updatedCount = 0;
            try
            {
                foreach (var model in models)
                {
                    if (model.EmpId > 0 )
                    {
                        var empCode = await _context.Employees
                            .Where(e => e.Id == model.EmpId && e.IsActive == true)
                            .Select(e => e.EmpCode)
                            .FirstOrDefaultAsync();
                        if (empCode == null)
                        {
                            result.IsSuccessful = false;
                            result.Message = $"Employee Id:{model.EmpId} not found.";
                            return result;
                        }
                        model.EmpCode = empCode;
                        // Find the processed salary records
                        var processedAllowanceData = await _context.SalarySpecialAllowances
                            .Where(w => w.IsActive
                                        && w.EmpId == model.EmpId
                                        && w.EmpCode == model.EmpCode
                                        && w.Month == model.Month
                                        && w.Year == model.Year
                                        )
                            .FirstOrDefaultAsync();

                        if (processedAllowanceData != null)
                        {
                            processedAllowanceData.Amount  = processedAllowanceData.Amount + model.Amount;
                            processedAllowanceData.UpdatedBy = _appUserService.UserId;
                            processedAllowanceData.Remarks = model.Remarks;
                            processedAllowanceData.UpdatedDate = DateTime.Now;

                            updatedCount++;
                        }
                        else
                        {
                            //add allowances records.
                            SalarySpecialAllowance specialAllowance = new SalarySpecialAllowance
                            {
                                EmpId = (int)model.EmpId,
                                EmpCode = model.EmpCode,
                                Month = model.Month,
                                Year = (int)model.Year,
                                Amount = model.Amount,
                                Remarks = model.Remarks,
                                CreatedBy = _appUserService.UserId, // or current user if you track that
                                CreatedDate = DateTime.Now,
                                IsActive = true
                            };
                            _context.SalarySpecialAllowances.Add(specialAllowance);
                            addedCount++;
                        }
                    }
                }

                if (addedCount > 0 || updatedCount > 0)
                {
                    int res = await _context.SaveChangesAsync();
                    if (res > 0)
                    {
                        result.IsSuccessful = true;
                        result.Message = $"{addedCount} allowance record(s) added and {updatedCount} updated successfully.";
                    }
                    else
                    {
                        result.IsSuccessful = false;
                        result.Message = $"{addedCount} allowance record(s) not added .";
                    }
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "Allowance records not added.";
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to add allowance records. " + ex.Message;
            }
            return result;
        }

        public async Task<ApiResult> UpdateSpecialAllowanceAsync(List<SalarySpecialAllowanceDTO> models)
        {
            var result = new ApiResult();

            if (models == null || !models.Any())
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }          
            int updatedCount = 0;
            try
            {
                foreach (var model in models)
                {
                    if (model.EmpId > 0 && model.Id > 0)
                    {
                        var empCode = await _context.Employees
                         .Where(e => e.Id == model.EmpId && e.IsActive == true)
                         .Select(e => e.EmpCode)
                         .FirstOrDefaultAsync();
                        if (empCode == null)
                        {
                            result.IsSuccessful = false;
                            result.Message = $"Employee Id:{model.EmpId} not found.";
                            return result;
                        }
                        model.EmpCode = empCode;
                        // Find the processed salary records
                        var processedAllowanceData = await _context.SalarySpecialAllowances
                            .Where(w => w.IsActive
                                        && w.EmpId == model.EmpId
                                        && w.EmpCode == model.EmpCode
                                        && w.Month == model.Month
                                        && w.Year == model.Year
                                        )
                            .FirstOrDefaultAsync();

                        if (processedAllowanceData != null)
                        {
                            processedAllowanceData.Amount = processedAllowanceData.Amount + model.Amount;
                            processedAllowanceData.UpdatedBy = _appUserService.UserId;
                            processedAllowanceData.Remarks = model.Remarks;
                            processedAllowanceData.UpdatedDate = DateTime.Now;

                            updatedCount++;
                        }                        
                    }
                }

                if ( updatedCount > 0)
                {
                    int res = await _context.SaveChangesAsync();
                    if (res > 0)
                    {
                        result.IsSuccessful = true;
                        result.Message = $"{updatedCount} allowance record(s) updated successfully.";
                    }
                    else
                    {
                        result.IsSuccessful = false;
                        result.Message = $"{updatedCount} allowance record(s) not updated.";
                    }
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "Allowance records not updated.";
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to update allowance records. " + ex.Message;
            }
            return result;
        }

        public async Task<ApiResult> DeleteSpecialAllowanceAsync(List<SalarySpecialAllowanceDTO> models)
        {
            var result = new ApiResult();

            if (models == null || !models.Any())
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }
            int deletedCount = 0;
            try
            {
                foreach (var model in models)
                {
                    if (model.EmpId > 0 && model.Id > 0)
                    {
                        // Find the processed salary records
                        var processedAllowanceData = await _context.SalarySpecialAllowances
                            .Where(w => w.IsActive
                                        && w.EmpId == model.EmpId
                                        && w.EmpCode == model.EmpCode
                                        && w.Month == model.Month
                                        && w.Year == model.Year
                                        && w.Id == model.Id)
                            .FirstOrDefaultAsync();

                        if (processedAllowanceData != null)
                        {
                            // Option 1: Remove from database
                            //_context.EmployeeSalaries.Remove(processedSalaryData);

                            // Option 2: Soft delete
                            processedAllowanceData.IsActive = false;
                            processedAllowanceData.UpdatedBy = _appUserService.UserId;
                            //processedAllowanceData.Remarks = $"Deactivated due to salary record deletion for {model.SalMonth} {model.SalYear}.";
                            processedAllowanceData.UpdatedDate = DateTime.Now;
                                                 
                            deletedCount++;
                        }
                    }
                }

                if (deletedCount > 0)
                {
                    int res = await _context.SaveChangesAsync();
                    if (res > 0)
                    {
                        result.IsSuccessful = true;
                        result.Message = $"{res} allowance record(s) deleted successfully.";
                    }
                    else
                    {
                        result.IsSuccessful = false;
                        result.Message = $"{deletedCount} allowance record(s) not deleted .";
                    }
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "No matching allowance records found to delete.";
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to delete allowance records. " + ex.Message;
            }
            return result;
        }

    }
}
