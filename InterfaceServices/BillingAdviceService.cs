using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class BillingAdviceService :IBillingAdviceService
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
        public BillingAdviceService(ApplicationDbContext context,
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

        public async Task<ApiResult<PagedResult<OrderBillingPaymentAdviceDTO>>> GetPaymentAdviceListAsync(
            int? deptId, string month, int year, int pageNumber, int pageSize,
            string? searchBillNo, int? searchStatus, string? searchPaymentAmount)
        {
            var apiResult = new ApiResult<PagedResult<OrderBillingPaymentAdviceDTO>>();

            var query = _context.OrderBillingPaymentAdvices.Include(s => s.AdviceItems).Where(w => w.IsActive).AsQueryable();

            // 🔍 Filters
            if (!string.IsNullOrEmpty(searchBillNo))
            {
                var billingIds = _context.OrderBillings
                    .Where(b => b.BillNo.Contains(searchBillNo))
                    .Select(b => b.Id)
                    .ToList();

                query = query.Where(pa =>
                    pa.AdviceItems.Any(ai => billingIds.Contains(ai.OrderBillingId)));
            }
    
            if (!string.IsNullOrEmpty(searchPaymentAmount) &&
                decimal.TryParse(searchPaymentAmount, out var billValue))
                query = query.Where(w => w.PaymentAmount == billValue);

            var totalRecords = await query.CountAsync();

            var data = await query                                                    
                .OrderByDescending(w => w.CreatedDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new OrderBillingPaymentAdviceDTO
                {
                    Id = s.Id,
                    PaymentDocNo = s.PaymentDocNo,
                    BankRefNo = s.BankRefNo,
                    PaymentReceivedACNo = s.PaymentReceivedACNo,
                    PaymentUTRNo = s.PaymentUTRNo,
                    PaymentAmount = s.PaymentAmount,
                    PaymentCurrency = s.PaymentCurrency,
                    PaymentAdviceDocPath = s.PaymentAdviceDocPath,
                    TDSAmount = s.TDSAmount,
                    OtherDeductionAmount = s.OtherDeductionAmount,
                    NetBillPaymentAmount = s.NetBillPaymentAmount,
                    PaymentReceivedDate = s.PaymentReceivedDate,
                    PaymentReceivedAmount = s.PaymentReceivedAmount,
                    PaymentDate = s.PaymentDate,                       
                    CreatedBy = _context.Users.Where(w => w.Id == s.CreatedBy).Select(u => u.FirstName).FirstOrDefault(),
                    CreatedDate = s.CreatedDate,
                    UpdatedBy = _context.Users.Where(w => w.Id == s.UpdatedBy).Select(u => u.FirstName).FirstOrDefault(),
                    UpdatedDate = s.UpdatedDate,
                    IsActive = s.IsActive,
                    Remarks = s.Remarks,
                    // 🟦 Billing Items
                    AdviceItems = s.AdviceItems
                        .Select(i => new OrderBillingPayAdviceItemDTO
                        {
                            Id = i.Id,
                            OrderBillingId = i.OrderBillingId,
                            OrderBillingNo = _context.OrderBillings
                                                .Where(ob => ob.Id == i.OrderBillingId)
                                                .Select(ob => ob.BillNo)
                                                .FirstOrDefault(),
                            OrderBillDate = _context.OrderBillings
                                                .Where(ob => ob.Id == i.OrderBillingId)
                                                .Select(ob => ob.BillDate)
                                                .FirstOrDefault(),

                            OrderBillAmount = _context.OrderBillings
                                                .Where(ob => ob.Id == i.OrderBillingId)
                                                .Select(ob => ob.TotalBillingAmount)
                                                .FirstOrDefault(),
                            OrderBillingPayAdviceId = i.OrderBillingPayAdviceId,
                            PaymentAmount = i.PaymentAmount,
                            TDSAmount = i.TDSAmount,
                            OtherDeductionAmount = i.OtherDeductionAmount,
                            NetBillPaymentAmount = i.NetBillPaymentAmount,
                            //PaymentReceivedDate = i.PaymentReceivedDate,
                            //PaymentDate = i.PaymentDate,
                            CreatedBy = _context.Users.Where(w => w.Id == i.CreatedBy).Select(u => u.FirstName).FirstOrDefault(),
                            CreatedDate = i.CreatedDate,
                            UpdatedBy = _context.Users.Where(w => w.Id == i.UpdatedBy).Select(u => u.FirstName).FirstOrDefault(),
                            UpdatedDate = i.UpdatedDate,
                            IsActive = i.IsActive
                        }).ToList(),                                
                })
                .ToListAsync();

            apiResult.Data = new PagedResult<OrderBillingPaymentAdviceDTO>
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

        public async Task<ApiResult> AddPaymentAdviceAsync(PaymentAdviceAddDTO model)
        {
            var result = new ApiResult();

            if (model == null || model.AdviceItems == null || !model.AdviceItems.Any())
            {
                result.IsSuccessful = false;
                result.Message = "Invalid payment advice data.";
                return result;
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            var existingAdvice = await _context.OrderBillingPaymentAdvices
                .FirstOrDefaultAsync(pa => pa.PaymentDocNo == model.PaymentDocNo && pa.IsActive);
            if (existingAdvice != null && existingAdvice.Id > 0)
            {
                await transaction.RollbackAsync();

                result.IsSuccessful = false;
                result.Message = $"Payment Advice saved successfully.";
            }
            try
            {
                // 1️⃣ SAVE HEADER
                var paymentAdvice = new OrderBillingPaymentAdvice
                {
                    PaymentDocNo = model.PaymentDocNo,
                    BankRefNo = model.BankRefNo,
                    PaymentReceivedACNo = model.PaymentReceivedACNo,
                    PaymentUTRNo = model.PaymentUTRNo,
                    PaymentAmount = model.PaymentAmount,
                    PaymentCurrency = model.PaymentCurrency,
                    TDSAmount = model.TDSAmount,
                    OtherDeductionAmount = model.OtherDeductionAmount,
                    NetBillPaymentAmount = model.NetBillPaymentAmount,
                    PaymentReceivedDate = model.PaymentReceivedDate,
                    IsActive = true,
                    Remarks = model.Remarks,
                    CreatedBy = _appUserService.UserId,
                    CreatedDate = DateTime.Now
                };

                _context.OrderBillingPaymentAdvices.Add(paymentAdvice);
                await _context.SaveChangesAsync(); // 🔑 Get Header ID

                // 2️⃣ SAVE ITEMS
                foreach (var item in model.AdviceItems)
                {
                    var adviceItem = new OrderBillingPayAdviceItem
                    {
                        OrderBillingPayAdviceId = paymentAdvice.Id,
                        OrderBillingId = item.OrderBillingId,
                        //Ord = item.OrderBillAmount,
                        PaymentAmount = item.PaymentAmount,
                        TDSAmount = item.TDSAmount,
                        OtherDeductionAmount = item.OtherDeductionAmount,
                        NetBillPaymentAmount = item.NetBillPaymentAmount,
                        //PaymentReceivedDate = item.PaymentReceivedDate,
                        //PaymentDate = item.PaymentDate,
                        IsActive = true,
                        CreatedBy = _appUserService.UserId,
                        CreatedDate = DateTime.Now
                    };

                    _context.OrderBillingPayAdviceItems.Add(adviceItem);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                result.IsSuccessful = true;
                result.Message = "Payment Advice saved successfully.";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                result.IsSuccessful = false;
                result.Message = ex.Message;
            }

            return result;
        }

       
    }
}
