using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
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



        //public async Task<ApiResult<PagedResult<OrderBillingDTO>>> GetOrderBillingListAsync(
        //    int? deptId, string month, int year, int pageNumber, int pageSize,
        //    string? searchBillNo, int? searchStatus, string? searchBillAmount)
        //{
        //    var apiResult = new ApiResult<PagedResult<OrderBillingDTO>>();

        //    var query = _context.OrderBillingPaymentAdvices
        //        .Include(s => s.)
        //        .Include(s => s.OrderBillingTransactions)
        //        .Where(w => w.IsActive == true)
        //        .AsQueryable();

        //    // 🔍 Filters
        //    if (!string.IsNullOrEmpty(searchBillNo))
        //        query = query.Where(w => w.BillNo.Contains(searchBillNo));

        //    if (searchStatus > 0)
        //        query = query.Where(w => w.StatusCode == searchStatus);

        //    if (!string.IsNullOrEmpty(searchBillAmount) &&
        //        decimal.TryParse(searchBillAmount, out var billValue))
        //        query = query.Where(w => w.TotalBillingAmount == billValue);

        //    var totalRecords = await query.CountAsync();

        //    var data = await query
        //        .Join(_context.CompanyMasters, Q => Q.CompanyId, CM => CM.Id, (Q, CM) => new { Q, CM })
        //        .Join(_context.ClientMasters, x => x.Q.ClientId, CL => CL.Id, (x, CL) => new { x.Q, x.CM, CL })
        //        .Join(_context.Departments, x => x.Q.DeptId, D => D.Id, (x, D) => new { x.Q, x.CM, x.CL, D })
        //        .Join(_context.Orders, x => x.Q.OrderId, O => O.Id, (x, O) => new { x.Q, x.CM, x.CL, x.D, O })
        //        .Join(_context.OrderBillingStatuss, x => x.Q.StatusCode, ST => ST.CurrentStatusCode,
        //            (x, ST) => new { x.Q, x.CM, x.CL, x.D, x.O, ST })
        //        .OrderByDescending(w => w.Q.CreatedDate)
        //        .Skip((pageNumber - 1) * pageSize)
        //        .Take(pageSize)
        //        .Select(s => new OrderBillingDTO
        //        {
        //            Id = s.Q.Id,
        //            BillNo = s.Q.BillNo,

        //            CompanyId = s.Q.CompanyId,
        //            Company = s.CM.Name,

        //            ClientId = s.Q.ClientId,
        //            Client = s.CL.Name,

        //            DeptId = s.Q.DeptId,
        //            Department = s.D.DeptName, // or s.D.DepartmentName if available

        //            OrderId = s.Q.OrderId,
        //            OrderNo = s.O.OrderNo,
        //            OrderValue = (decimal)s.O.OrderValue,
        //            BillDateFrom = s.Q.BillDateFrom,
        //            BillDateTo = s.Q.BillDateTo,
        //            BillAmount = s.Q.BillAmount,
        //            GstAmount = s.Q.GstAmount,
        //            CGSTAmount = s.Q.CGSTAmount,
        //            SGSTAmount = s.Q.SGSTAmount,
        //            IGSTAmount = s.Q.IGSTAmount,
        //            CGSTPerc = s.Q.CGSTPerc,
        //            SGSTPerc = s.Q.SGSTPerc,
        //            IGSTPerc = s.Q.IGSTPerc,

        //            StatusCode = s.ST.Name,
        //            TotalBillingAmount = s.Q.TotalBillingAmount,
        //            Remarks = s.Q.Remarks,

        //            CreatedBy = s.Q.CreatedBy,
        //            CreatedDate = s.Q.CreatedDate,
        //            UpdatedBy = s.Q.UpdatedBy,
        //            UpdatedDate = s.Q.UpdatedDate,
        //            IsActive = s.Q.IsActive,

        //            // 🟦 Billing Items
        //            OrderBillingItems = s.Q.OrderBillingItems
        //                .Select(i => new OrderBillingItemDTO
        //                {
        //                    Id = i.Id,
        //                    OrderBillingId = i.OrderBillingId,
        //                    ItemNo = i.ItemNo,
        //                    Description = i.Description,
        //                    Rate = i.Rate,
        //                    Amount = i.Amount,
        //                    UOM = i.UOM,
        //                    Remarks = i.Remarks,
        //                    CreatedBy = i.CreatedBy,
        //                    CreatedDate = i.CreatedDate,
        //                    UpdatedBy = i.UpdatedBy,
        //                    UpdatedDate = i.UpdatedDate,
        //                    IsActive = i.IsActive
        //                }).ToList(),

        //            // 🟦 Billing Transactions
        //            OrderBillingTransactions = s.Q.OrderBillingTransactions
        //                .Select(t => new OrderBillingTransactionDTO
        //                {
        //                    Id = t.Id,
        //                    OrderBillingId = t.OrderBillingId,
        //                    StatusCode = t.StatusCode,
        //                    Remarks = t.Remarks,
        //                    CreatedBy = t.CreatedBy,
        //                    CreatedDate = t.CreatedDate,
        //                    UpdatedBy = t.UpdatedBy,
        //                    UpdatedDate = t.UpdatedDate,
        //                    IsActive = t.IsActive
        //                }).ToList()
        //        })
        //        .ToListAsync();

        //    apiResult.Data = new PagedResult<OrderBillingDTO>
        //    {
        //        Items = data,
        //        PageNumber = pageNumber,
        //        PageSize = pageSize,
        //        TotalRecords = totalRecords
        //    };

        //    apiResult.IsSuccessful = data.Count > 0;
        //    apiResult.Message = apiResult.IsSuccessful ? "Success" : "No Data found.";

        //    return apiResult;
        //}



        //public async Task<ApiResult> AddOrderBillingAsync(OrderBillingAddDTO model)
        //{
        //    var result = new ApiResult();

        //    if (model == null)
        //    {
        //        result.IsSuccessful = false;
        //        result.Message = "No data provided.";
        //        return result;
        //    }

        //    using var transaction = await _context.Database.BeginTransactionAsync();

        //    try
        //    {
        //        // ----------------------------------------------------
        //        // 1️⃣ GET MASTER DATA
        //        // ----------------------------------------------------
        //        var company = await _context.CompanyMasters.FirstOrDefaultAsync(x => x.Id == model.CompanyId);
        //        var client = await _context.ClientMasters.FirstOrDefaultAsync(x => x.Id == model.ClientId);
        //        var dept = await _context.Departments.FirstOrDefaultAsync(x => x.Id == model.DeptId);

        //        if (company == null || client == null || dept == null)
        //        {
        //            result.IsSuccessful = false;
        //            result.Message = "Invalid company, client or department.";
        //            return result;
        //        }

        //        // ----------------------------------------------------
        //        // 2️⃣ SIMPLE INCREASING SEQUENCE BILL NO
        //        // ----------------------------------------------------
        //        string prefix = $"{client.Code}{company.PAN}{dept.DeptCode}";
        //        // Prefix example → "CL001CO001DP001"

        //        // Find last bill with same prefix
        //        string lastBillNo = await _context.OrderBillings
        //            .Where(x => x.BillNo.StartsWith(prefix))
        //            .OrderByDescending(x => x.BillNo)
        //            .Select(x => x.BillNo)
        //            .FirstOrDefaultAsync();

        //        long nextSeq = 1;

        //        if (!string.IsNullOrEmpty(lastBillNo))
        //        {
        //            string seqPart = lastBillNo.Substring(prefix.Length);

        //            if (long.TryParse(seqPart, out long lastSeq))
        //                nextSeq = lastSeq + 1;
        //        }

        //        string billNo = prefix + nextSeq.ToString();
        //        // FINAL EXAMPLE → CL001CO001DP00115

        //        // ----------------------------------------------------
        //        // 3️⃣ BUILD ORDER BILLING MAIN ENTRY
        //        // ----------------------------------------------------
        //        decimal totalItemsAmount = model.OrderBillingItems.Sum(i => i.Amount);
        //        decimal gstAmount = totalItemsAmount * 0.18m;
        //        decimal totalBilling = totalItemsAmount + gstAmount;

        //        var billing = new OrderBilling
        //        {
        //            BillNo = (model.BillNo == null || model.BillNo == "") ? billNo : model.BillNo,
        //            CompanyId = (int)model.CompanyId,
        //            ClientId = (int)model.ClientId,
        //            DeptId = (int)model.DeptId,
        //            OrderId = (int)model.OrderId,

        //            //BillDate = DateTime.Now,


        //            BillDateFrom = model.BillDateFrom,
        //            BillDateTo = model.BillDateTo,

        //            BillAmount = totalItemsAmount,
        //            GstAmount = gstAmount,

        //            IGSTAmount = model.IGSTAmount,
        //            CGSTAmount = model.CGSTAmount,
        //            SGSTAmount = model.SGSTAmount,

        //            IGSTPerc = model.IGSTPerc,
        //            CGSTPerc = model.CGSTPerc,
        //            SGSTPerc = model.SGSTPerc,

        //            TotalBillingAmount = totalBilling,
        //            StatusCode = 100,

        //            Remarks = model.Remarks,

        //            CreatedBy = _appUserService.UserId,
        //            CreatedDate = DateTime.Now,
        //            IsActive = true
        //        };

        //        _context.OrderBillings.Add(billing);
        //        await _context.SaveChangesAsync();

        //        // ----------------------------------------------------
        //        // 4️⃣ SAVE ORDER BILLING ITEMS
        //        // ----------------------------------------------------
        //        foreach (var item in model.OrderBillingItems)
        //        {
        //            var newItem = new OrderBillingItem
        //            {
        //                OrderBillingId = billing.Id,
        //                ItemNo = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.ItemNo).FirstOrDefault(),
        //                OrderItemId = item.OrderItemId,
        //                Description = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.Description).FirstOrDefault(),
        //                Rate = item.Rate,
        //                Amount = item.Amount,
        //                UOM = item.UOM,
        //                Remarks = item.Remarks,

        //                CreatedBy = _appUserService.UserId,
        //                CreatedDate = DateTime.Now,
        //                IsActive = true
        //            };

        //            _context.OrderBillingItems.Add(newItem);
        //        }

        //        await _context.SaveChangesAsync();

        //        // ----------------------------------------------------
        //        // 5️⃣ ADD TRANSACTION ENTRY
        //        // ----------------------------------------------------
        //        var billingTransaction = new OrderBillingTransaction
        //        {
        //            OrderBillingId = billing.Id,
        //            StatusCode = billing.StatusCode.Value,
        //            Remarks = "Billing created",
        //            CreatedBy = _appUserService.UserId,
        //            CreatedDate = DateTime.Now,
        //            IsActive = true
        //        };

        //        _context.OrderBillingTransactions.Add(billingTransaction);
        //        var res = await _context.SaveChangesAsync();
        //        if (res > 0)
        //        {
        //            await transaction.CommitAsync();
        //            result.IsSuccessful = true;
        //            result.Message = $"Order Billing '{billNo}' created successfully.";
        //        }
        //        else
        //        {
        //            await transaction.RollbackAsync();
        //            result.IsSuccessful = false;
        //            result.Message = $"Order bill not generated,please try again.";
        //        }

        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        result.IsSuccessful = false;
        //        result.Message = "Failed to generate Order Billing. " + ex.Message;
        //    }

        //    return result;
        //}

        public Task<ApiResult<PagedResult<OrderBillingDTO>>> GetBillingAdviceListAsync(int? deptId, string month, int year, int pageNumber, int pageSize, string searchBillNo, int? searchStatus, string searchBillAmount)
        {
            throw new NotImplementedException();
        }

        public Task<ApiResult> AddBillingAdviceAsync(OrderBillingAddDTO model)
        {
            throw new NotImplementedException();
        }
    }
}
