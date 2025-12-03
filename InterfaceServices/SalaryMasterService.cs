using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class SalaryMasterService : ISalaryMasterService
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
        public SalaryMasterService(ApplicationDbContext context,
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


        public async Task<ApiResult<PagedResult<SalaryMasterDTO>>> GetSalaryMasterListAsync(
        int? deptId, string month, int year, int pageNumber, int pageSize,
         string? searchName, string? searchSalType, string? searchRate)
        {
            var apiResult = new ApiResult<PagedResult<SalaryMasterDTO>>();

            var query = _context.SalaryMasters
                .Include(s => s.SalaryTransactions)
                .Where(w => w.IsActive == true)
                .AsQueryable();

            // 🔍 Filters
            if (!string.IsNullOrEmpty(searchName))
                query = query.Where(w => w.Name.Contains(searchName));

            if (!string.IsNullOrEmpty(searchSalType))
                query = query.Where(w => w.SalType.Contains(searchSalType));

            if (!string.IsNullOrEmpty(searchRate) && decimal.TryParse(searchRate, out var rateValue))
                query = query.Where(w => w.Rate == rateValue);

            var totalRecords = await query.CountAsync();

            var data = await query
                .OrderBy(w => w.Name)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new SalaryMasterDTO
                {
                    Id = s.Id,
                    Name = s.Name,
                    SalType = s.SalType,
                    Rate = s.Rate,
                    Basic = s.Basic,
                    Dearness_Allowance = s.Dearness_Allowance,
                    HRA_Perc = s.HRA_Perc,
                    Conveyance_Perc = s.Conveyance_Perc,
                    Education_Perc = s.Education_Perc,
                    Weekly_Allowance = s.Weekly_Allowance,
                    Special_Allowance = s.Special_Allowance,
                    Earning_Bonus = s.Earning_Bonus,
                    Earning_Leave = s.Earning_Leave,
                    Earning_Advance = s.Earning_Advance,
                    PF_Perc_Employee = s.PF_Perc_Employee,
                    PF_Perc_Employer = s.PF_Perc_Employer,
                    ESI_Perc_Employee = s.ESI_Perc_Employee,
                    ESI_Perc_Employer = s.ESI_Perc_Employer,
                    TDS_Perc = s.TDS_Perc,
                    Deduction_Advance = s.Deduction_Advance,
                    Deduction_Bonus = s.Deduction_Bonus,
                    Deduction_Leave = s.Deduction_Leave,
                    CreatedBy = _context.Users.Where(w => w.Id == s.CreatedBy).Select(u => u.UserName).FirstOrDefault(),
                    CreatedDate = s.CreatedDate,
                    UpdatedBy = _context.Users.Where(w => w.Id == s.UpdatedBy).Select(u => u.UserName).FirstOrDefault(),
                    UpdatedDate = s.UpdatedDate,
                    SalaryTransactions = s.SalaryTransactions.ToList()
                })
                .ToListAsync();

            apiResult.Data = new PagedResult<SalaryMasterDTO>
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


        public async Task<ApiResult> AddSalaryMasterAsync(List<SalaryMasterDTO> models)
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
                    var salaryMaster = new SalaryMaster
                    {
                        Name = model.Name,
                        SalType = model.SalType,
                        Rate = model.Rate,
                        Basic = model.Basic,
                        Dearness_Allowance = model.Dearness_Allowance,
                        HRA_Perc = model.HRA_Perc,
                        Conveyance_Perc = model.Conveyance_Perc,
                        Education_Perc = model.Education_Perc,
                        Weekly_Allowance = model.Weekly_Allowance,
                        Special_Allowance = model.Special_Allowance,
                        Earning_Bonus = model.Earning_Bonus,
                        Earning_Leave = model.Earning_Leave,
                        Earning_Advance = model.Earning_Advance,
                        PF_Perc_Employee = model.PF_Perc_Employee,
                        PF_Perc_Employer = model.PF_Perc_Employer,
                        ESI_Perc_Employee = model.ESI_Perc_Employee,
                        ESI_Perc_Employer = model.ESI_Perc_Employer,
                        TDS_Perc = model.TDS_Perc,
                        Deduction_Advance = model.Deduction_Advance,
                        Deduction_Bonus = model.Deduction_Bonus,
                        Deduction_Leave = model.Deduction_Leave,
                        IsActive = true,
                        CreatedDate = DateTime.Now,
                        CreatedBy = _appUserService.UserId
                    };

                    _context.SalaryMasters.Add(salaryMaster);
                    await _context.SaveChangesAsync(); // Save to get the Id

                    // ✅ Create SalaryMasterTransaction snapshot
                    var transaction = new SalaryMasterTransaction
                    {
                        SalaryMasterId = salaryMaster.Id,
                        EffectiveFrom = DateTime.Now,
                        EffectiveTo = null,
                        Name = salaryMaster.Name,
                        SalType = salaryMaster.SalType,
                        Rate = salaryMaster.Rate,
                        Basic = salaryMaster.Basic,
                        Dearness_Allowance = salaryMaster.Dearness_Allowance,
                        HRA_Perc = salaryMaster.HRA_Perc,
                        Conveyance_Perc = salaryMaster.Conveyance_Perc,
                        Education_Perc = salaryMaster.Education_Perc,
                        Weekly_Allowance = salaryMaster.Weekly_Allowance,
                        Special_Allowance = salaryMaster.Special_Allowance,
                        Earning_Bonus = salaryMaster.Earning_Bonus,
                        Earning_Leave = salaryMaster.Earning_Leave,
                        Earning_Advance = salaryMaster.Earning_Advance,
                        PF_Perc_Employee = salaryMaster.PF_Perc_Employee,
                        PF_Perc_Employer = salaryMaster.PF_Perc_Employer,
                        ESI_Perc_Employee = salaryMaster.ESI_Perc_Employee,
                        ESI_Perc_Employer = salaryMaster.ESI_Perc_Employer,
                        TDS_Perc = salaryMaster.TDS_Perc,
                        Deduction_Advance = salaryMaster.Deduction_Advance,
                        Deduction_Bonus = salaryMaster.Deduction_Bonus,
                        Deduction_Leave = salaryMaster.Deduction_Leave,
                        CreatedOn = DateTime.Now,
                        UpdatedBy = _appUserService.UserId,
                        IsActive = true
                    };

                    _context.SalaryMasterTransactions.Add(transaction);
                    addedCount++;
                }

                await _context.SaveChangesAsync();

                result.IsSuccessful = true;
                result.Message = $"{addedCount} Salary Master record(s) added successfully.";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to add Salary Master records. " + ex.Message;
            }

            return result;
        }


        public async Task<ApiResult> UpdateSalaryMasterAsync(List<SalaryMasterDTO> models)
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
                    var existing = await _context.SalaryMasters
                        .Include(s => s.SalaryTransactions)
                        .FirstOrDefaultAsync(s => s.Id == model.Id);

                    if (existing == null)
                        continue;

                    // ✅ Close the previous transaction
                    var lastTransaction = existing.SalaryTransactions
                        .Where(t => t.IsActive)
                        .OrderByDescending(t => t.EffectiveFrom)
                        .FirstOrDefault();

                    if (lastTransaction != null)
                    {
                        lastTransaction.EffectiveTo = DateTime.Now;
                        //lastTransaction.IsActive = false;
                    }

                    // ✅ Update master fields
                    existing.Name = model.Name;
                    existing.SalType = model.SalType;
                    existing.Rate = model.Rate;
                    existing.Basic = model.Basic;
                    existing.Dearness_Allowance = model.Dearness_Allowance;
                    existing.HRA_Perc = model.HRA_Perc;
                    existing.Conveyance_Perc = model.Conveyance_Perc;
                    existing.Education_Perc = model.Education_Perc;
                    existing.Weekly_Allowance = model.Weekly_Allowance;
                    existing.Special_Allowance = model.Special_Allowance;
                    existing.Earning_Bonus = model.Earning_Bonus;
                    existing.Earning_Leave = model.Earning_Leave;
                    existing.Earning_Advance = model.Earning_Advance;
                    existing.PF_Perc_Employee = model.PF_Perc_Employee;
                    existing.PF_Perc_Employer = model.PF_Perc_Employer;
                    existing.ESI_Perc_Employee = model.ESI_Perc_Employee;
                    existing.ESI_Perc_Employer = model.ESI_Perc_Employer;
                    existing.TDS_Perc = model.TDS_Perc;
                    existing.Deduction_Advance = model.Deduction_Advance;
                    existing.Deduction_Bonus = model.Deduction_Bonus;
                    existing.Deduction_Leave = model.Deduction_Leave;
                    existing.UpdatedDate = DateTime.Now;
                    existing.UpdatedBy = _appUserService.UserId;

                    // ✅ Add new transaction snapshot
                    var newTransaction = new SalaryMasterTransaction
                    {
                        SalaryMasterId = existing.Id,
                        EffectiveFrom = DateTime.Now,
                        Name = existing.Name,
                        SalType = existing.SalType,
                        Rate = existing.Rate,
                        Basic = existing.Basic,
                        Dearness_Allowance = existing.Dearness_Allowance,
                        HRA_Perc = existing.HRA_Perc,
                        Conveyance_Perc = existing.Conveyance_Perc,
                        Education_Perc = existing.Education_Perc,
                        Weekly_Allowance = existing.Weekly_Allowance,
                        Special_Allowance = existing.Special_Allowance,
                        Earning_Bonus = existing.Earning_Bonus,
                        Earning_Leave = existing.Earning_Leave,
                        Earning_Advance = existing.Earning_Advance,
                        PF_Perc_Employee = existing.PF_Perc_Employee,
                        PF_Perc_Employer = existing.PF_Perc_Employer,
                        ESI_Perc_Employee = existing.ESI_Perc_Employee,
                        ESI_Perc_Employer = existing.ESI_Perc_Employer,
                        TDS_Perc = existing.TDS_Perc,
                        Deduction_Advance = existing.Deduction_Advance,
                        Deduction_Bonus = existing.Deduction_Bonus,
                        Deduction_Leave = existing.Deduction_Leave,
                        CreatedOn = DateTime.Now,
                        UpdatedBy = _appUserService.UserId,
                        IsActive = true
                    };

                    _context.SalaryMasterTransactions.Add(newTransaction);
                    updatedCount++;
                }

                await _context.SaveChangesAsync();

                result.IsSuccessful = updatedCount > 0;
                result.Message = result.IsSuccessful
                    ? $"{updatedCount} Salary Master record(s) updated successfully."
                    : "No Salary Master records were updated.";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to update Salary Master records. " + ex.Message;
            }

            return result;
        }


        public async Task<ApiResult> DeleteSalaryMasterAsync(List<SalaryMasterDTO> models)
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
                    var existing = await _context.SalaryMasters
                        .Include(s => s.SalaryTransactions)
                        .FirstOrDefaultAsync(s => s.Id == model.Id);

                    if (existing != null)
                    {
                        existing.IsActive = false;
                        existing.UpdatedDate = DateTime.Now;
                        existing.UpdatedBy = _appUserService.UserId;

                        foreach (var tr in existing.SalaryTransactions)
                        {
                            tr.IsActive = false;
                            tr.UpdatedBy = _appUserService.UserId;
                            tr.EffectiveTo = DateTime.Now;
                        }

                        deletedCount++;
                    }
                }

                if (deletedCount > 0)
                {
                    await _context.SaveChangesAsync();
                    result.IsSuccessful = true;
                    result.Message = $"{deletedCount} Salary Master record(s) deleted successfully.";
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
                result.Message = "Failed to delete Salary Master records. " + ex.Message;
            }

            return result;
        }



        public async Task<ApiResult> UpdateSalaryTransactionMasterAsync(List<SalaryMasterDTO> models)
        {
            var result = new ApiResult();

            if (models == null || !models.Any())
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var modelIds = models.Select(m => m.Id).Distinct().ToList();
                var transactionIds = models.Select(m => m.SalTransactionId).Distinct().ToList();

                // -------------------------------------------------------
                // 1) LOAD ALL REQUIRED SalaryMasters + Transactions
                //    (Only ONE DB Call)
                // -------------------------------------------------------
                var salaryMasters = await _context.SalaryMasters
                    .Include(s => s.SalaryTransactions)
                    .Where(s => modelIds.Contains(s.Id))
                    .ToListAsync();

                int updatedCount = 0;

                // -------------------------------------------------------
                // 2) Update SalaryTransactions FIRST
                // -------------------------------------------------------
                foreach (var model in models)
                {
                    var existing = salaryMasters.FirstOrDefault(s => s.Id == model.Id);
                    if (existing == null)
                        continue;

                    var transactionToUpdate = existing.SalaryTransactions
                        .FirstOrDefault(t => t.Id == model.SalTransactionId);

                    if (transactionToUpdate == null)
                        continue;

                    transactionToUpdate.EffectiveFrom = (DateTime)model.EffectiveFrom;
                    transactionToUpdate.EffectiveTo = model.EffectiveTo;
                    transactionToUpdate.Rate = model.Rate;
                    transactionToUpdate.Basic = model.Basic;
                    transactionToUpdate.Dearness_Allowance = model.Dearness_Allowance;
                    transactionToUpdate.HRA_Perc = model.HRA_Perc;
                    transactionToUpdate.Conveyance_Perc = model.Conveyance_Perc;
                    transactionToUpdate.Education_Perc = model.Education_Perc;
                    transactionToUpdate.Weekly_Allowance = model.Weekly_Allowance;
                    transactionToUpdate.Special_Allowance = model.Special_Allowance;
                    transactionToUpdate.Earning_Bonus = model.Earning_Bonus;
                    transactionToUpdate.Earning_Leave = model.Earning_Leave;
                    transactionToUpdate.Earning_Advance = model.Earning_Advance;
                    transactionToUpdate.PF_Perc_Employee = model.PF_Perc_Employee;
                    transactionToUpdate.PF_Perc_Employer = model.PF_Perc_Employer;
                    transactionToUpdate.ESI_Perc_Employee = model.ESI_Perc_Employee;
                    transactionToUpdate.ESI_Perc_Employer = model.ESI_Perc_Employer;
                    transactionToUpdate.TDS_Perc = model.TDS_Perc;
                    transactionToUpdate.Deduction_Advance = model.Deduction_Advance;
                    transactionToUpdate.Deduction_Bonus = model.Deduction_Bonus;
                    transactionToUpdate.Deduction_Leave = model.Deduction_Leave;
                    transactionToUpdate.UpdatedBy = _appUserService.UserId;

                    transactionToUpdate.IsActive = (bool)model.IsActive;

                    updatedCount++;
                }

                // -------------------------------------------------------
                // 3) Update SalaryMaster based on latest Active Transaction
                // -------------------------------------------------------
                foreach (var model in models)
                {
                    var existing = salaryMasters.FirstOrDefault(s => s.Id == model.Id);
                    if (existing == null)
                        continue;

                    var lastTransaction = existing.SalaryTransactions
                        .Where(t => t.IsActive)
                        .OrderByDescending(t => t.EffectiveFrom)
                        .FirstOrDefault();

                    if (lastTransaction == null)
                        continue;

                    existing.Name = lastTransaction.Name;
                    existing.SalType = lastTransaction.SalType;
                    existing.Rate = lastTransaction.Rate;
                    existing.Basic = lastTransaction.Basic;
                    existing.Dearness_Allowance = lastTransaction.Dearness_Allowance;
                    existing.HRA_Perc = lastTransaction.HRA_Perc;
                    existing.Conveyance_Perc = lastTransaction.Conveyance_Perc;
                    existing.Education_Perc = lastTransaction.Education_Perc;
                    existing.Weekly_Allowance = lastTransaction.Weekly_Allowance;
                    existing.Special_Allowance = lastTransaction.Special_Allowance;
                    existing.Earning_Bonus = lastTransaction.Earning_Bonus;
                    existing.Earning_Leave = lastTransaction.Earning_Leave;
                    existing.Earning_Advance = lastTransaction.Earning_Advance;
                    existing.PF_Perc_Employee = lastTransaction.PF_Perc_Employee;
                    existing.PF_Perc_Employer = lastTransaction.PF_Perc_Employer;
                    existing.ESI_Perc_Employee = lastTransaction.ESI_Perc_Employee;
                    existing.ESI_Perc_Employer = lastTransaction.ESI_Perc_Employer;
                    existing.TDS_Perc = lastTransaction.TDS_Perc;
                    existing.Deduction_Advance = lastTransaction.Deduction_Advance;
                    existing.Deduction_Bonus = lastTransaction.Deduction_Bonus;
                    existing.Deduction_Leave = lastTransaction.Deduction_Leave;
                    existing.UpdatedDate = DateTime.Now;
                    existing.UpdatedBy = _appUserService.UserId;

                    updatedCount++;
                }

                // -------------------------------------------------------
                // 4) SINGLE SaveChanges call (VERY FAST)
                // -------------------------------------------------------
                var res = await _context.SaveChangesAsync();

                // -------------------------------------------------------
                // 5) COMMIT TRANSACTION
                // -------------------------------------------------------
                if (res > 0)
                {
                    await transaction.CommitAsync();
                }
                else
                {
                    await transaction.RollbackAsync();
                }

                result.IsSuccessful = res > 0;
                result.Message = $"{updatedCount} Salary Master record(s) updated successfully.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                result.IsSuccessful = false;
                result.Message = "Failed to update Salary Master records. " + ex.Message;
            }

            return result;
        }


        public async Task<ApiResult> DeleteSalaryMasterTransactionAsync(List<SalaryMasterTransaction> models)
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

                    var transactionToDelete = await _context.SalaryMasterTransactions
                        .FirstOrDefaultAsync(t => t.Id == model.Id);

                    transactionToDelete.IsActive = false;
                    transactionToDelete.UpdatedBy = _appUserService.UserId;
                    transactionToDelete.EffectiveTo = DateTime.Now;
                    
                    deletedCount++;
                }

                if (deletedCount > 0)
                {
                    await _context.SaveChangesAsync();
                    result.IsSuccessful = true;
                    result.Message = $"{deletedCount} Salary Master transaction record(s) deleted successfully.";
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
                result.Message = "Failed to delete Salary Master transaction records. " + ex.Message;
            }

            return result;
        }
    }
}
