using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class SalaryAdjustmentService :ISalaryAdjustmentService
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
        public SalaryAdjustmentService(ApplicationDbContext context,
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

        public async Task<ApiResult<PagedResult<SalaryAdjustmentDTO>>> GetSalaryAdjustmentListAsync(int? deptId, string month, int year, int pageNumber, int pageSize, string? searchEmpName, string? searchEmpCode, string? searchDesignation)
        {
            var apiResult = new ApiResult<PagedResult<SalaryAdjustmentDTO>>();
            var query = _context.SalaryAdjustments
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
                .Select(s => new SalaryAdjustmentDTO
                {
                    Id = s.es.Id,
                    EmpId = s.e.Id,
                    EmpName = s.e.EmpName,
                    EmpCode = s.e.EmpCode,
                    Designation = s.e.Designation,
                    Month = s.es.Month,
                    Year = s.es.Year,
                    AdjustType = s.es.AdjustType,
                    AdjustAmount = s.es.AdjustAmount,
                    Remarks = s.es.Remarks,
                    CreatedBy = _context.Users.Where(w => w.Id == s.es.CreatedBy).Select(n => n.FirstName).FirstOrDefault(),
                    CreatedDate = s.es.CreatedDate,
                    UpdatedBy = _context.Users.Where(w => w.Id == s.es.UpdatedBy).Select(n => n.FirstName).FirstOrDefault(),
                    UpdatedDate = s.es.UpdatedDate,
                    IsActive = s.es.IsActive
                })
                .ToListAsync();

            apiResult.Data = new PagedResult<SalaryAdjustmentDTO>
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

        public async Task<ApiResult> AddSalaryAdjustmentAsync(List<SalaryAdjustmentDTO> models)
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
                    if (model.EmpId > 0)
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
                        var processedAdjustmenteData = await _context.SalaryAdjustments
                            .Where(w => w.IsActive
                                        && w.EmpId == model.EmpId
                                        && w.EmpCode == model.EmpCode
                                        && w.Month == model.Month
                                        && w.Year == model.Year
                                        )
                            .FirstOrDefaultAsync();

                        if (processedAdjustmenteData != null)
                        {
                            // ✅ Apply adjustment based on type
                            if (model.AdjustType == -1)
                                processedAdjustmenteData.AdjustAmount -= model.AdjustAmount;  // subtract
                            else
                                processedAdjustmenteData.AdjustAmount += model.AdjustAmount;  // add
                            processedAdjustmenteData.AdjustType = model.AdjustType;
                            processedAdjustmenteData.UpdatedBy = _appUserService.UserId;
                            processedAdjustmenteData.Remarks = model.Remarks;
                            processedAdjustmenteData.UpdatedDate = DateTime.Now;

                            updatedCount++;
                        }
                        else
                        {
                            // ✅ Add new record
                            SalaryAdjustment salaryAdjustment = new SalaryAdjustment
                            {
                                EmpId = (int)model.EmpId,
                                EmpCode = model.EmpCode,
                                Month = model.Month,
                                Year = (int)model.Year,
                                AdjustAmount = model.AdjustAmount,
                                AdjustType = model.AdjustType,
                                Remarks = model.Remarks,
                                CreatedBy = _appUserService.UserId,
                                CreatedDate = DateTime.Now,
                                IsActive = true
                            };

                            _context.SalaryAdjustments.Add(salaryAdjustment);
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
                        result.Message = $"{addedCount} adjustment record(s) added and {updatedCount} updated successfully.";
                    }
                    else
                    {
                        result.IsSuccessful = false;
                        result.Message = $"{addedCount} adjustment record(s) not added .";
                    }
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "adjustment records not added.";
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to add adjustment records. " + ex.Message;
            }
            return result;
        }

        public async Task<ApiResult> UpdateSalaryAdjustmentAsync(List<SalaryAdjustmentDTO> models)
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
                        var processedAdjustmenteData = await _context.SalaryAdjustments
                            .Where(w => w.IsActive
                                        && w.EmpId == model.EmpId
                                        && w.EmpCode == model.EmpCode
                                        && w.Month == model.Month
                                        && w.Year == model.Year
                                        )
                            .FirstOrDefaultAsync();

                        if (processedAdjustmenteData != null)
                        {
                            // ✅ Apply adjustment based on type
                            if (model.AdjustType == -1)
                                processedAdjustmenteData.AdjustAmount -= model.AdjustAmount;  // subtract
                            else
                                processedAdjustmenteData.AdjustAmount += model.AdjustAmount;  // add
                            processedAdjustmenteData.AdjustType = model.AdjustType;
                            processedAdjustmenteData.UpdatedBy = _appUserService.UserId;
                            processedAdjustmenteData.Remarks = model.Remarks;
                            processedAdjustmenteData.UpdatedDate = DateTime.Now;

                            updatedCount++;
                        }
                    }
                }

                if (updatedCount > 0)
                {
                    int res = await _context.SaveChangesAsync();
                    if (res > 0)
                    {
                        result.IsSuccessful = true;
                        result.Message = $"{updatedCount} adjustment record(s) updated successfully.";
                    }
                    else
                    {
                        result.IsSuccessful = false;
                        result.Message = $"{updatedCount} adjustment record(s) not updated.";
                    }
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "adjustment records not updated.";
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to update adjustment records. " + ex.Message;
            }
            return result;
        }

        public async Task<ApiResult> DeleteSalaryAdjustmentAsync(List<SalaryAdjustmentDTO> models)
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
                        var processedAdjustmenteData = await _context.SalaryAdjustments
                            .Where(w => w.IsActive
                                        && w.EmpId == model.EmpId
                                        && w.EmpCode == model.EmpCode
                                        && w.Month == model.Month
                                        && w.Year == model.Year
                                        )
                            .FirstOrDefaultAsync();

                        if (processedAdjustmenteData != null)
                        {
                            //// ✅ Apply adjustment based on type
                            //if (model.AdjustType == -1)
                            //    processedAdjustmenteData.AdjustAmount -= model.AdjustAmount;  // subtract
                            //else
                            //    processedAdjustmenteData.AdjustAmount += model.AdjustAmount;  // add
                            processedAdjustmenteData.IsActive = false;
                            processedAdjustmenteData.UpdatedBy = _appUserService.UserId;
                            processedAdjustmenteData.Remarks = model.Remarks;
                            processedAdjustmenteData.UpdatedDate = DateTime.Now;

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
