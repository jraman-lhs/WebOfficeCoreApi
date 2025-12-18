using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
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
                .FirstOrDefaultAsync(pa => pa.PaymentDocNo.Trim() == model.PaymentDocNo.Trim() && pa.IsActive);
            if (existingAdvice != null && existingAdvice.Id > 0)
            {
                await transaction.RollbackAsync();

                result.IsSuccessful = false;
                result.Message = $"Payment Advice No {model.PaymentDocNo} already exist.";
                return result;
            }

            //check in the payment advice if some order billing id already exist
            var adviceItemBillingNo = _context.OrderBillingPayAdviceItems
                .Where(ai => ai.IsActive == true)
                .Select(ai => ai.OrderBillingId)
                .ToList();

            if (model.AdviceItems.Any(ai => adviceItemBillingNo.Contains(ai.OrderBillingId)))
            {
                //var existingBillngNos = model.AdviceItems
                //    .Where(ai => adviceItemBillingNo.Contains(ai.OrderBillingId))
                //    .Select(ai => _context.OrderBillings
                //        .Where(ob => ob.Id == ai.OrderBillingId && ob.StatusCode == 103)
                //        .Select(ob => ob.BillNo)
                //        .FirstOrDefault())
                //    .Distinct()
                //    .ToList();

                var existingBillngNos =
                            (from ai in model.AdviceItems
                             join ob in _context.OrderBillings
                                 on ai.OrderBillingId equals ob.Id
                             where adviceItemBillingNo.Contains(ai.OrderBillingId)
                                   && ob.StatusCode == 103
                                   && ob.BillNo != null
                             select ob.BillNo)
                            .Distinct()
                            .ToList();


                if (existingBillngNos.Count > 0)
                {
                    // Format as:
                    // 1. BILL001
                    // 2. BILL002
                    var formattedBills = string.Join(
                        Environment.NewLine,
                        existingBillngNos.Select((billNo, index) => $"{index + 1}. {billNo}")
                    );

                    await transaction.RollbackAsync();

                    result.IsSuccessful = false;
                    result.Message =
                        $"The following Bill No(s) are already added and payment received in another Payment Advice No {model.PaymentDocNo}:" +
                        Environment.NewLine +
                        formattedBills;

                    return result;
                }        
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
                    PaymentReceivedAmount = model.PaymentReceivedAmount,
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

              

                //after save changes suceesfull update the payment status in order billing table.
                foreach(var item in model.AdviceItems)
                {
                    var billingToUpdate = await _context.OrderBillings
                        .FirstOrDefaultAsync(b => b.Id == item.OrderBillingId && b.IsActive == true);

                    if (billingToUpdate == null)
                    {
                        result.IsSuccessful = false;
                        result.Message = "Order Billing not found.";
                        return result;
                    }

                    if (billingToUpdate != null)
                    {
                        billingToUpdate.StatusCode = item.StatusCode; // or whatever status you want to set
                        billingToUpdate.UpdatedBy = _appUserService.UserId;
                        billingToUpdate.UpdatedDate = DateTime.Now;

                        billingToUpdate.PaymentReceivedDate = model.PaymentReceivedDate;
                        billingToUpdate.PaymentAmount = item.PaymentAmount;
                        billingToUpdate.PaymentRemarks = item.Remarks;
                    }
                 
                    var billingTransaction = new OrderBillingTransaction
                    {
                        OrderBillingId = billingToUpdate.Id,
                        StatusCode = item.StatusCode,
                        Remarks = "Billing status updated",
                        CreatedBy = _appUserService.UserId,
                        CreatedDate = DateTime.Now,
                        IsActive = true
                    };

                    _context.OrderBillingTransactions.Add(billingTransaction);

                }
                //update order billing payment status
                var res = await _context.SaveChangesAsync();

                if (res > 0)
                {
                    await transaction.CommitAsync();
                    result.IsSuccessful = true;
                    result.Message = "Payment Advice saved successfully.";
                }
                else
                {
                    await transaction.RollbackAsync();
                    result.IsSuccessful = true;
                    result.Message = "Failed to save payment advice.";
                }
              
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                result.IsSuccessful = false;
                result.Message = ex.Message;
            }

            return result;
        }


        //delete billing advice

        public async Task<ApiResult> DeletePaymentAdvice(int id, OrderBillingPaymentAdviceDTO model)
        {
            var result = new ApiResult();
            if (model == null)
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }

            if (id != model.Id)
            {
                result.IsSuccessful = false;
                result.Message = "Provided data of payment advice to delete is invalid.";
                return result;
            }
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {           
                var advice = await _context.OrderBillingPaymentAdvices
                    .Include(b => b.AdviceItems)
                    .FirstOrDefaultAsync(b => b.Id == id && b.IsActive == true);

                if (advice == null)
                {
                    result.IsSuccessful = false;
                    result.Message = "Payment advice not found.";
                    return result;
                }
                //var billingTransaction = new OrderBillingTransaction
                //{
                //    OrderBillingId = advice.Id,
                //    StatusCode = 000,
                //    Remarks = "Billing Deleted",
                //    CreatedBy = _appUserService.UserId,
                //    CreatedDate = DateTime.Now,
                //    IsActive = true
                //};

                //_context.OrderBillingTransactions.Add(billingTransaction);
                _context.OrderBillingPaymentAdvices.Remove(advice);

                foreach (var item in advice.AdviceItems)
                {
                    var billingToUpdate = await _context.OrderBillings
                        .FirstOrDefaultAsync(b => b.Id == item.OrderBillingId && b.IsActive == true);

                    if (billingToUpdate == null)
                    {
                        await transaction.RollbackAsync();
                        result.IsSuccessful = false;
                        result.Message = "Order Billing not found.";
                        return result;
                    }

                    if (billingToUpdate != null)
                    {
                        billingToUpdate.StatusCode = 100; // or whatever status you want to set
                        billingToUpdate.UpdatedBy = _appUserService.UserId;
                        billingToUpdate.UpdatedDate = DateTime.Now;

                        billingToUpdate.PaymentReceivedDate = null;
                        billingToUpdate.PaymentAmount = null;
                        billingToUpdate.PaymentRemarks = "Bill deleted from the advice.";
                    }

                    var billingTransaction = new OrderBillingTransaction
                    {
                        OrderBillingId = billingToUpdate.Id,
                        StatusCode = 100,
                        Remarks = "Bill deleted from the advice.",
                        CreatedBy = _appUserService.UserId,
                        CreatedDate = DateTime.Now,
                        IsActive = true
                    };

                    _context.OrderBillingTransactions.Add(billingTransaction);

                }

                var res = await _context.SaveChangesAsync();

                if (res > 0)
                {
                    await transaction.CommitAsync();
                    result.IsSuccessful = true;
                    result.Message = $"Payment advice '{advice.PaymentDocNo}' deleted successfully.";
                }
                else
                {
                    await transaction.RollbackAsync();
                    result.IsSuccessful = false;
                    result.Message = "Failed to delete payment advice.";
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                result.IsSuccessful = false;
                result.Message = "Failed to delete payment advice. " + ex.Message;
            }

            return result;
        }

    }
}
