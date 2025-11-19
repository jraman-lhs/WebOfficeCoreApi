using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class DoWoMasterService : IDoWoMaster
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
        public DoWoMasterService(ApplicationDbContext context,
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

        public async Task<ApiResult<PagedResult<DoWoMasterDTO>>> GetDoWoMasterListAsync(
            int? deptId, string month, int year, int pageNumber, int pageSize,
         string? empName, string? searchEmpCode, string? searchOrderType, string? searchRate, string? searchOrderNo, string? searchOrderItemNo)
        {
            var apiResult = new ApiResult<PagedResult<DoWoMasterDTO>>();

            var query = _context.DoWoMasters
                 .Join(_context.Employees, WO => WO.EmpId, E => E.Id, (WO, E) => new { WO, E })
                //.Where(w => w..IsActive == true)
                .AsQueryable();

            // 🔍 Filters
            if (!string.IsNullOrEmpty(empName))
                query = query.Where(w => w.E.EmpName.Contains(empName));

            if (!string.IsNullOrEmpty(searchEmpCode))
                query = query.Where(w => w.E.EmpCode.Contains(searchEmpCode));

            if (!string.IsNullOrEmpty(searchOrderType))
                query = query.Where(w => w.WO.OrderType.Contains(searchOrderType));

            if (!string.IsNullOrEmpty(searchRate) && decimal.TryParse(searchRate, out var rateValue))
                query = query.Where(w => w.WO.Rate == rateValue);


            if (!string.IsNullOrEmpty(searchOrderNo) && decimal.TryParse(searchOrderNo, out var OrderNo))
                query = query.Where(w => w.WO.OrderNo == OrderNo);

            if (!string.IsNullOrEmpty(searchOrderItemNo))
                query = query.Where(w => w.WO.OrderItemNo.Contains(searchOrderItemNo));

            var totalRecords = await query.CountAsync();

            var data = await query
                .OrderBy(w => w.WO.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new DoWoMasterDTO
                {
                    Id = s.WO.Id,
                    EmpCode = s.E.EmpCode,
                    EmpName = s.E.EmpName,
                    EmpId = s.E.Id,
                    OrderType = s.WO.OrderType,
                    OrderNo = s.WO.OrderNo,
                    OrderItemNo = s.WO.OrderItemNo,
                    Rate = s.WO.Rate,
                    ValidFrom = s.WO.ValidFrom,
                    ValidTo = s.WO.ValidTo,
                    CreatedBy = _context.Users.Where(w => w.Id == s.WO.CreatedBy).Select(u => u.UserName).FirstOrDefault(),
                    CreatedDate = s.WO.CreatedDate,
                    UpdatedBy = _context.Users.Where(w => w.Id == s.WO.UpdatedBy).Select(u => u.UserName).FirstOrDefault(),
                    UpdatedDate = s.WO.UpdatedDate,
                    IsActive = s.WO.IsActive
                })
                .ToListAsync();

            apiResult.Data = new PagedResult<DoWoMasterDTO>
            {
                Items = data,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalRecords = totalRecords
            };

            apiResult.IsSuccessful = data.Count > 0;
            apiResult.Message = apiResult.IsSuccessful ? "Success" : "No Data found.";

            return apiResult;
        }


        public async Task<ApiResult> AddDoWoMasterAsync(List<DoWoMasterDTO> models)
        {
            var result = new ApiResult();

            if (models == null || !models.Any())
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }

            int addedCount = 0;

            try
            {
                foreach (var model in models)
                {
                    // ✅ Create main SalaryMaster
                    var data = new DoWoMaster
                    {
                        EmpId = model.EmpId,
                        OrderType = model.OrderType,
                        OrderNo = model.OrderNo,
                        OrderItemNo = model.OrderItemNo,
                        Rate = model.Rate,
                        ValidFrom = model.ValidFrom,
                        ValidTo = model.ValidTo,
                        IsActive = true,
                        CreatedDate = DateTime.Now,
                        CreatedBy = _appUserService.UserId
                    };

                    _context.DoWoMasters.Add(data);
                    await _context.SaveChangesAsync(); // Save to get the Id

                    addedCount++;
                }

                await _context.SaveChangesAsync();

                result.IsSuccessful = true;
                result.Message = $"{addedCount} Do Master record(s) added successfully.";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to add Do Master records. " + ex.Message;
            }

            return result;
        }


        public async Task<ApiResult> UpdateDoWoMasterAsync(List<DoWoMasterDTO> models)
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
                    var existing = await _context.DoWoMasters
                        .FirstOrDefaultAsync(s => s.Id == model.Id);

                    if (existing == null)
                        continue;

                    // ✅ Update master fields
                    existing.EmpId = model.EmpId;
                    existing.OrderNo = model.OrderNo;
                    existing.Rate = model.Rate;
                    existing.OrderItemNo = model.OrderItemNo;
                    existing.OrderType = model.OrderType;
                    existing.ValidFrom = model.ValidFrom;
                    existing.ValidTo = model.ValidTo;
                    existing.UpdatedDate = DateTime.Now;
                    existing.UpdatedBy = _appUserService.UserId;
                    existing.IsActive = model.IsActive;

                    updatedCount++;
                }

                await _context.SaveChangesAsync();

                result.IsSuccessful = updatedCount > 0;
                result.Message = result.IsSuccessful
                    ? $"{updatedCount} Do Master record(s) updated successfully."
                    : "No Do Master records were updated.";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to update Do Master records. " + ex.Message;
            }

            return result;
        }


        public async Task<ApiResult> DeleteDoWoMasterAsync(List<DoWoMasterDTO> models)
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
                    var existing = await _context.DoWoMasters                        
                        .FirstOrDefaultAsync(s => s.Id == model.Id);

                    if (existing != null)
                    {
                        existing.IsActive = false;
                        existing.UpdatedDate = DateTime.Now;
                        existing.UpdatedBy = _appUserService.UserId;
                       
                        deletedCount++;
                    }
                }

                if (deletedCount > 0)
                {
                    await _context.SaveChangesAsync();
                    result.IsSuccessful = true;
                    result.Message = $"{deletedCount} Do Master record(s) deleted successfully.";
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "No matching records found to delete.";
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to delete Do Master records. " + ex.Message;
            }

            return result;
        }

    }
}
