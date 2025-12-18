using DocumentFormat.OpenXml.Office2010.Excel;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class OrderBillingService : IOrderBillingService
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
        public OrderBillingService(ApplicationDbContext context,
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



        public async Task<ApiResult<PagedResult<OrderBillingDTO>>> GetOrderBillingListAsync(
            int? deptId, string month, int year, int pageNumber, int pageSize,
            string? searchBillNo, int? searchStatus, string? searchBillAmount)
        {
            var apiResult = new ApiResult<PagedResult<OrderBillingDTO>>();

            var query = _context.OrderBillings
                .Include(s => s.OrderBillingItems)
                .Include(s => s.OrderBillingTransactions)
                .Where(w => w.IsActive == true)
                .AsQueryable();

            // 🔍 Filters

            if (deptId > 0)
                query = query.Where(w => w.DeptId == deptId);

            if (year > 0)
            {
                query = query.Where(w =>
                    !w.BillDate.HasValue || w.BillDate.Value.Year == year);
            }

            if (!string.IsNullOrEmpty(month) &&
               decimal.TryParse(month, out var mon))
                query = query.Where(w => w.BillDate.Value.Month == mon);

            if (!string.IsNullOrEmpty(searchBillNo))
                query = query.Where(w => w.BillNo.Contains(searchBillNo));

            if (searchStatus > 0)
                query = query.Where(w => w.StatusCode == searchStatus);

            if (!string.IsNullOrEmpty(searchBillAmount) &&
                decimal.TryParse(searchBillAmount, out var billValue))
                query = query.Where(w => w.TotalBillingAmount == billValue);

            var totalRecords = await query.CountAsync();

            var data = await query
                .Join(_context.CompanyMasters, Q => Q.CompanyId, CM => CM.Id, (Q, CM) => new { Q, CM })
                .Join(_context.ClientMasters, x => x.Q.ClientId, CL => CL.Id, (x, CL) => new { x.Q, x.CM, CL })
                .Join(_context.Departments, x => x.Q.DeptId, D => D.Id, (x, D) => new { x.Q, x.CM, x.CL, D })
                .Join(_context.Orders, x => x.Q.OrderId, O => O.Id, (x, O) => new { x.Q, x.CM, x.CL, x.D, O })
                .Join(_context.OrderBillingStatuss, x => x.Q.StatusCode, ST => ST.CurrentStatusCode,
                    (x, ST) => new { x.Q, x.CM, x.CL, x.D, x.O, ST })
                .OrderByDescending(w => w.Q.CreatedDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new OrderBillingDTO
                {
                    Id = s.Q.Id,
                    BillNo = s.Q.BillNo,

                    CompanyId = s.Q.CompanyId,
                    Company = s.CM.Name,

                    ClientId = s.Q.ClientId,
                    Client = s.CL.Name,

                    DeptId = s.Q.DeptId,
                    Department = s.D.DeptName, // or s.D.DepartmentName if available

                    OrderId = s.Q.OrderId,
                    OrderNo = s.O.OrderNo,
                    OrderValue = (decimal)s.O.OrderValue,
                    BillDateFrom = s.Q.BillDateFrom,
                    BillDateTo = s.Q.BillDateTo,
                    BillDate = s.Q.BillDate,
                    BillAmount = s.Q.BillAmount,
                    GstAmount = s.Q.GstAmount,
                    CGSTAmount = s.Q.CGSTAmount,
                    SGSTAmount = s.Q.SGSTAmount,
                    IGSTAmount = s.Q.IGSTAmount,
                    CGSTPerc = s.Q.CGSTPerc,
                    SGSTPerc = s.Q.SGSTPerc,
                    IGSTPerc = s.Q.IGSTPerc,

                    Status = s.ST.Name,
                    TotalBillingAmount = s.Q.TotalBillingAmount,
                    Remarks = s.Q.Remarks,

                    CreatedBy = s.Q.CreatedBy,
                    CreatedDate = s.Q.CreatedDate,
                    UpdatedBy = s.Q.UpdatedBy,
                    UpdatedDate = s.Q.UpdatedDate,
                    IsActive = s.Q.IsActive,

                    // 🟦 Billing Items
                    OrderBillingItems = s.Q.OrderBillingItems
                        .Select(i => new OrderBillingItemDTO
                        {
                            Id = i.Id,
                            OrderBillingId = i.OrderBillingId,
                            ItemNo = i.ItemNo,
                            OrderItemId = _context.OrderItems.Where(w => w.OrderId == s.Q.OrderId && w.ItemNo.Trim() == i.ItemNo.Trim()).Select(s => s.Id).FirstOrDefault(),
                            Description = i.Description,
                            Rate = i.Rate,
                            Amount = i.Amount,
                            UOM = i.UOM,
                            Remarks = i.Remarks,
                            CreatedBy = i.CreatedBy,
                            CreatedDate = i.CreatedDate,
                            UpdatedBy = i.UpdatedBy,
                            UpdatedDate = i.UpdatedDate,
                            IsActive = i.IsActive,
                            Quantity = i.Quantity
                        }).ToList(),

                    // 🟦 Billing Transactions
                    OrderBillingTransactions = s.Q.OrderBillingTransactions
                        .Select(t => new OrderBillingTransactionDTO
                        {
                            Id = t.Id,
                            OrderBillingId = t.OrderBillingId,
                            StatusCode = t.StatusCode,
                            Remarks = t.Remarks,
                            CreatedBy = t.CreatedBy,
                            CreatedDate = t.CreatedDate,
                            UpdatedBy = t.UpdatedBy,
                            UpdatedDate = t.UpdatedDate,
                            IsActive = t.IsActive
                        }).ToList()
                })
                .ToListAsync();

            apiResult.Data = new PagedResult<OrderBillingDTO>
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



        public async Task<ApiResult> AddOrderBillingAsync(OrderBillingAddDTO model)
        {
            var result = new ApiResult();

            if (model == null)
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // ----------------------------------------------------
                // 1️⃣ GET MASTER DATA
                // ----------------------------------------------------
                var company = await _context.CompanyMasters.FirstOrDefaultAsync(x => x.Id == model.CompanyId);
                var client = await _context.ClientMasters.FirstOrDefaultAsync(x => x.Id == model.ClientId);
                var dept = await _context.Departments.FirstOrDefaultAsync(x => x.Id == model.DeptId);

                if (company == null || client == null || dept == null)
                {
                    result.IsSuccessful = false;
                    result.Message = "Invalid company, client or department.";
                    return result;
                }

                // ----------------------------------------------------
                // 2️⃣ SIMPLE INCREASING SEQUENCE BILL NO
                // ----------------------------------------------------
                string prefix = $"{client.Code}{company.PAN}{dept.DeptCode}";
                // Prefix example → "CL001CO001DP001"

                // Find last bill with same prefix
                string lastBillNo = await _context.OrderBillings
                    .Where(x => x.BillNo.StartsWith(prefix))
                    .OrderByDescending(x => x.BillNo)
                    .Select(x => x.BillNo)
                    .FirstOrDefaultAsync();

                long nextSeq = 1;

                if (!string.IsNullOrEmpty(lastBillNo))
                {
                    string seqPart = lastBillNo.Substring(prefix.Length);

                    if (long.TryParse(seqPart, out long lastSeq))
                        nextSeq = lastSeq + 1;
                }

                string billNo = prefix + nextSeq.ToString();
                // FINAL EXAMPLE → CL001CO001DP00115

                // ----------------------------------------------------
                // 3️⃣ BUILD ORDER BILLING MAIN ENTRY
                // ----------------------------------------------------
                decimal totalItemsAmount = model.OrderBillingItems.Sum(i => i.Amount);
                decimal gstAmount = totalItemsAmount * 0.18m;
                decimal totalBilling = totalItemsAmount + gstAmount;

                //check if bill no aready exist return.
                var lastBillNoExist = _context.OrderBillings.Where(w => w.IsActive == true && w.BillNo.Trim() == model.BillNo.Trim()).Any();
                if (lastBillNoExist == true)
                {
                    await transaction.RollbackAsync();
                    result.IsSuccessful = false;
                    result.Message = $"Order Bill no already exist!!";
                    return result;
                }

                var billing = new OrderBilling
                {
                    BillNo = (model.BillNo == null || model.BillNo == "") ? billNo : model.BillNo,
                    CompanyId = (int)model.CompanyId,
                    ClientId = (int)model.ClientId,
                    DeptId = (int)model.DeptId,
                    OrderId = (int)model.OrderId,

                    BillDate = model.BillDate,


                    BillDateFrom = model.BillDateFrom,
                    BillDateTo = model.BillDateTo,

                    BillAmount = totalItemsAmount,
                    GstAmount = gstAmount,

                    IGSTAmount = model.IGSTAmount,
                    CGSTAmount = model.CGSTAmount,
                    SGSTAmount = model.SGSTAmount,

                    IGSTPerc = model.IGSTPerc,
                    CGSTPerc = model.CGSTPerc,
                    SGSTPerc = model.SGSTPerc,

                    TotalBillingAmount = totalBilling,
                    StatusCode = 100,

                    Remarks = model.Remarks,

                    CreatedBy = _appUserService.UserId,
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };

                _context.OrderBillings.Add(billing);
                await _context.SaveChangesAsync();

                // ----------------------------------------------------
                // 4️⃣ SAVE ORDER BILLING ITEMS
                // ----------------------------------------------------
                foreach (var item in model.OrderBillingItems)
                {
                    var newItem = new OrderBillingItem
                    {
                        OrderBillingId = billing.Id,
                        ItemNo = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.ItemNo).FirstOrDefault(),
                        OrderItemId = item.OrderItemId,
                        Description = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.Description).FirstOrDefault(),
                        Rate = item.Rate,
                        Amount = item.Amount,
                        UOM = item.UOM,
                        Remarks = item.Remarks,
                        Quantity = item.Quantity,
                        CreatedBy = _appUserService.UserId,
                        CreatedDate = DateTime.Now,
                        IsActive = true
                    };

                    _context.OrderBillingItems.Add(newItem);
                }

                await _context.SaveChangesAsync();

                // ----------------------------------------------------
                // 5️⃣ ADD TRANSACTION ENTRY
                // ----------------------------------------------------
                var billingTransaction = new OrderBillingTransaction
                {
                    OrderBillingId = billing.Id,
                    StatusCode = billing.StatusCode.Value,
                    Remarks = "Billing created",
                    CreatedBy = _appUserService.UserId,
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };

                _context.OrderBillingTransactions.Add(billingTransaction);
                var res = await _context.SaveChangesAsync();
                if (res > 0)
                {
                    await transaction.CommitAsync();
                    result.IsSuccessful = true;
                    result.Message = $"Order Billing '{billNo}' created successfully.";
                }
                else
                {
                    await transaction.RollbackAsync();
                    result.IsSuccessful = false;
                    result.Message = $"Order bill not generated,please try again.";
                }

            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                result.IsSuccessful = false;
                result.Message = "Failed to generate Order Billing. " + ex.Message;
            }

            return result;
        }


        public async Task<ApiResult> UpdateOrderBillingAsync(int id, OrderBillingAddDTO model)
        {
            var result = new ApiResult();

            if (model == null)
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1️⃣ GET EXISTING ORDER BILLING
                var billing = await _context.OrderBillings
                    .Include(b => b.OrderBillingItems)
                    .FirstOrDefaultAsync(b => b.Id == id && b.IsActive == true);

                if (billing == null)
                {
                    result.IsSuccessful = false;
                    result.Message = "Order Billing not found.";
                    return result;
                }

                // 2️⃣ GET MASTER DATA
                var company = await _context.CompanyMasters.FirstOrDefaultAsync(x => x.Id == model.CompanyId);
                var client = await _context.ClientMasters.FirstOrDefaultAsync(x => x.Id == model.ClientId);
                var dept = await _context.Departments.FirstOrDefaultAsync(x => x.Id == model.DeptId);

                if (company == null || client == null || dept == null)
                {
                    result.IsSuccessful = false;
                    result.Message = "Invalid company, client or department.";
                    return result;
                }

                // 3️⃣ UPDATE HEADER DATA
                billing.CompanyId = (int)model.CompanyId;
                billing.ClientId = (int)model.ClientId;
                billing.DeptId = (int)model.DeptId;
                billing.OrderId = (int)model.OrderId;

                billing.BillDate = model.BillDate;
                billing.BillDateFrom = model.BillDateFrom;
                billing.BillDateTo = model.BillDateTo;

                decimal totalItemsAmount = model.OrderBillingItems.Sum(i => i.Amount);
                decimal gstAmount = totalItemsAmount * 0.18m; // or model-based if dynamic

                billing.BillAmount = totalItemsAmount;
                billing.GstAmount = gstAmount;

                billing.IGSTAmount = model.IGSTAmount;
                billing.CGSTAmount = model.CGSTAmount;
                billing.SGSTAmount = model.SGSTAmount;

                billing.IGSTPerc = model.IGSTPerc;
                billing.CGSTPerc = model.CGSTPerc;
                billing.SGSTPerc = model.SGSTPerc;

                billing.TotalBillingAmount = totalItemsAmount + gstAmount;
                billing.Remarks = model.Remarks;

                billing.UpdatedBy = _appUserService.UserId;
                billing.UpdatedDate = DateTime.Now;

                // 4️⃣ UPDATE CHILD ITEMS
                // Remove existing items that are not in new list
                var existingItemIds = model.OrderBillingItems.Select(i => i.Id).Where(id => id > 0).ToList();
                var itemsToRemove = billing.OrderBillingItems.Where(i => !existingItemIds.Contains(i.Id)).ToList();
                _context.OrderBillingItems.RemoveRange(itemsToRemove);

                foreach (var item in model.OrderBillingItems)
                {
                    if (item.Id > 0)
                    {
                        // Update existing item
                        var existingItem = billing.OrderBillingItems.FirstOrDefault(i => i.Id == item.Id);
                        if (existingItem != null)
                        {
                            existingItem.OrderItemId = item.OrderItemId;
                            existingItem.ItemNo = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.ItemNo).FirstOrDefault();
                            existingItem.Description = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.Description).FirstOrDefault();
                            existingItem.Rate = item.Rate;
                            existingItem.Amount = item.Amount;
                            existingItem.UOM = item.UOM;
                            existingItem.Remarks = item.Remarks;
                            existingItem.Quantity = item.Quantity;
                            existingItem.UpdatedBy = _appUserService.UserId;
                            existingItem.UpdatedDate = DateTime.Now;
                        }
                    }
                    else
                    {
                        // Add new item
                        var newItem = new OrderBillingItem
                        {
                            OrderBillingId = billing.Id,
                            OrderItemId = item.OrderItemId,
                            ItemNo = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.ItemNo).FirstOrDefault(),
                            Description = _context.OrderItems.Where(w => w.Id == item.OrderItemId).Select(s => s.Description).FirstOrDefault(),
                            Rate = item.Rate,
                            Amount = item.Amount,
                            UOM = item.UOM,
                            Remarks = item.Remarks,
                            CreatedBy = _appUserService.UserId,
                            CreatedDate = DateTime.Now,
                            IsActive = true
                        };

                        _context.OrderBillingItems.Add(newItem);
                    }
                }

                // 5️⃣ ADD TRANSACTION ENTRY
                var billingTransaction = new OrderBillingTransaction
                {
                    OrderBillingId = billing.Id,
                    StatusCode = billing.StatusCode ?? 100,
                    Remarks = "Billing updated",
                    CreatedBy = _appUserService.UserId,
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };

                _context.OrderBillingTransactions.Add(billingTransaction);

                var res = await _context.SaveChangesAsync();
                if (res > 0)
                {
                    await transaction.CommitAsync();
                    result.IsSuccessful = true;
                    result.Message = $"Order Billing '{billing.BillNo}' updated successfully.";
                }
                else
                {
                    await transaction.RollbackAsync();
                    result.IsSuccessful = false;
                    result.Message = "Failed to update Order Billing.";
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                result.IsSuccessful = false;
                result.Message = "Failed to update Order Billing. " + ex.Message;
            }

            return result;
        }

        public async Task<ApiResult> DeleteOrderBilling(int id, OrderBillingAddDTO model)
        {
            var result = new ApiResult();

            if (model == null)
            {
                result.IsSuccessful = false;
                result.Message = "No data provided.";
                return result;
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1️⃣ GET EXISTING ORDER BILLING
                var billing = await _context.OrderBillings
                    .Include(b => b.OrderBillingItems)
                    .FirstOrDefaultAsync(b => b.Id == id && b.IsActive == true);

                if (billing == null)
                {
                    result.IsSuccessful = false;
                    result.Message = "Order Billing not found.";
                    return result;
                }                                             
                var billingTransaction = new OrderBillingTransaction
                {
                    OrderBillingId = billing.Id,
                    StatusCode = 000,
                    Remarks = "Billing Deleted",
                    CreatedBy = _appUserService.UserId,
                    CreatedDate = DateTime.Now,
                    IsActive = true
                };

                _context.OrderBillingTransactions.Add(billingTransaction);
                _context.OrderBillings.Remove(billing);
                var res = await _context.SaveChangesAsync();

                if (res > 0)
                {
                    await transaction.CommitAsync();
                    result.IsSuccessful = true;
                    result.Message = $"Order Billing '{billing.BillNo}' deleted successfully.";
                }
                else
                {
                    await transaction.RollbackAsync();
                    result.IsSuccessful = false;
                    result.Message = "Failed to delete Order Billing.";
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                result.IsSuccessful = false;
                result.Message = "Failed to delete Order Billing. " + ex.Message;
            }

            return result;
        }

        public async Task<ApiResult<List<OrderItemDTO>>> GetOrderItemsAsync(int orderId)
        {
            var result = new ApiResult<List<OrderItemDTO>>();

            try
            {
                var items = await _context.OrderItems
                    .Where(x => x.OrderId == orderId && x.IsActive == true)
                    .Select(x => new OrderItemDTO
                    {
                        Id = x.Id,
                        OrderId = x.OrderId,
                        ItemNo = x.ItemNo,
                        ItemCode = x.ItemCode,
                        Description = x.Description,
                        Rate = x.Rate,
                        Quantity = x.Quantity,
                        Amount = x.Amount,
                        UOM = x.UOM
                    })
                    .ToListAsync();

                result.Data = items;
                result.IsSuccessful = true;
                result.Message = items.Count > 0 ? "Success" : "No Items Found";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to load order items: " + ex.Message;
            }

            return result;
        }

        public Task<ApiResult<OrderBillingDTO>> GetOrderBillingByIdAsync(int id)
        {
            throw new NotImplementedException();
        }


        public async Task<(byte[] FileBytes, string FileName)> ExportOrderBillingTxtFilesAsync(
                             string Month, int Year, int? deptId = 0)
        {
            Month = Month.ToUpper();

            int monthNumber = DateTime.ParseExact(Month, "MMMM", null).Month;

            // Selected month date range
            var monthStart = new DateTime(Year, monthNumber, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            string fileName = $"ORDER_BILLING_{Month}_{Year}.txt";

            // ----------------------------------------
            // 1️⃣ Fetch billing records by overlap
            // ----------------------------------------
            var billings = await _context.OrderBillings
                .Include(x => x.OrderBillingItems)
                .Include(x => x.OrderBillingTransactions)
                .Join(_context.ClientMasters, o => o.ClientId, c => c.Id, (o, c) => new { o, c })
                .Where(x =>
                    x.o.IsActive == true &&
                    x.o.BillDateFrom <= monthEnd &&
                    x.o.BillDateTo >= monthStart &&
                    (deptId == 0 || x.o.DeptId == deptId)
                )
                .Select(s => new
                {
                    s.o.BillDateFrom,
                    s.o.BillDateTo,
                    Client = s.c.Name,
                    s.o.BillAmount,
                    s.o.TotalBillingAmount,
                    s.o.CGSTAmount,
                    s.o.SGSTAmount,
                    s.o.CGSTPerc,
                    s.o.SGSTPerc
                })
                .OrderBy(s => s.BillDateFrom)
                .ToListAsync();

            if (!billings.Any())
                return (Array.Empty<byte>(), fileName);

            // ----------------------------------------
            // 2️⃣ Build TXT content
            // ----------------------------------------
            var sb = new StringBuilder();

            foreach (var b in billings)
            {
                string billDateStr = b.BillDateFrom.ToString("d-MMM-yy");

                string line =
                    $"{billDateStr}," +
                    $"\"{b.Client}\",\"\",\"Sale\"," +
                    $"{-b.BillAmount:0.00},,\"\",\"Manpower Supply\",\"\",\"\",," +
                    $"{b.TotalBillingAmount:0.00},\"\",\"C Gst {b.CGSTPerc}%\",\"\",\"\",," +
                    $"{b.CGSTAmount:0.00},\"\",\"S Gst {b.SGSTPerc}%\",\"\",\"\",," +
                    $"{b.SGSTAmount:0.00},";

                sb.AppendLine(line);
            }

            // Convert string to byte array
            var fileBytes = Encoding.UTF8.GetBytes(sb.ToString());

            return (fileBytes, fileName);
        }

        public async Task<ApiResult<List<OrderItemAttendanceDTO>>> GetOrderItemsIdAsync(
            int orderItemId,
            int orderId,
            string fromDate,
            string toDate)
        {
            var result = new ApiResult<List<OrderItemAttendanceDTO>>();

            try
            {
                DateTime start = DateTime.Parse(fromDate);
                DateTime end = DateTime.Parse(toDate);


                var orderType = _context.Orders
                    .Where(w => w.Id == orderId && w.IsActive)
                    .Select(s => s.OrderTypeId)
                    .FirstOrDefault();

                var orderTypeName = _context.OrderTypeMasters
                    .Where(w => w.IsActive == true && w.Id == orderType)
                    .Select(s => s.Code)
                    .FirstOrDefault() ?? "";
                           
                // ----------------------------------------------
                // Load raw data
                // ----------------------------------------------
                var rawItems = await _context.OrderItemEmpMappings
                    .Join(_context.Employees, OIM => OIM.EmpId, E => E.Id, (OIM, E) => new { OIM, E })
                    .Join(_context.EmployeeSalaries, OIM_E => OIM_E.OIM.EmpId, ES => ES.EmpId,
                        (OIM_E, ES) => new { OIM_E, ES })
                    .Where(x =>
                        x.OIM_E.OIM.IsActive == true &&
                        x.OIM_E.E.IsActive == true &&
                        x.ES.IsActive &&
                        x.OIM_E.OIM.OrderItemId == orderItemId
                    )
                    .ToListAsync();

                // ----------------------------------------------
                // Filter by salary month/year range
                // ----------------------------------------------
                var filtered = rawItems.Where(x =>
                {
                    int monthNum = MonthStringToNumber(x.ES.SalMonth);
                    DateTime salaryDate = new DateTime(x.ES.SalYear, monthNum, 1);

                    return salaryDate >= new DateTime(start.Year, start.Month, 1)
                        && salaryDate <= new DateTime(end.Year, end.Month, 1);
                }).ToList();

                if (!filtered.Any())
                {
                    result.Data = new List<OrderItemAttendanceDTO>();
                    result.IsSuccessful = false;
                    result.Message = "No salary data found";
                    return result;
                }

                // ----------------------------------------------
                // ItemType → Code → Salary Field Mapping
                // ----------------------------------------------
                var salaryMap = new Dictionary<string, Func<EmployeeSalary, decimal>>(StringComparer.OrdinalIgnoreCase)
                   {
                    { "BSC", s => s.Basic },
                    { "PF", s => s.PF_Employer },
                    { "ESIC", s => s.ESIC_Employer },
                    { "HRA", s => s.HRA },
                    { "DA", s => s.DA },
                    { "ALLWNC", s => s.Conv_Allow },
                    { "SPLALLWNC", s => s.Spl_Allow },
                    { "OTHALLWNC", s => s.Other_Allowance },
                    { "TDS", s => s.TDS },
                    { "PROTAX", s => (decimal)s.ProTax_Deduction },
                    { "INSRNC", s => s.Adjustment },
                    { "LV", s => s.Deduction_Leave },
                    { "BNS", s => s.Deduction_Bonus },
                     { "WKALLWNC", s => s.Weekly_Allow },

                    // PF + ESIC → both combined
                    { "PF+ESIC", s => s.PF_Employer + s.ESIC_Employer },
                     
                    };

                // ----------------------------------------------
                // Retrieve ItemType & Code
                // ----------------------------------------------
                decimal totalQty = 0;

                var itemTypeId = _context.OrderItems
                    .Where(w => w.Id == orderItemId && w.IsActive)
                    .Select(s => s.ItemTypeId)
                    .FirstOrDefault();

                string itemTypeCode = "";

                if (itemTypeId > 0)
                {
                    itemTypeCode = _context.ItemTypeMasters
                        .Where(w => w.IsActive == true && w.Id == itemTypeId)
                        .Select(s => s.Code)
                        .FirstOrDefault() ?? "";
                }

                // ----------------------------------------------
                // Calculate QTY from correct Salary Field
                // ----------------------------------------------
                if (!string.IsNullOrEmpty(itemTypeCode) &&
                    salaryMap.TryGetValue(itemTypeCode.ToUpper(), out var selector) && itemTypeCode != "ATTQTY")
                {
                    // 👍 Matched salary field
                    totalQty = filtered.Sum(x =>
                    {
                        if (x.ES.WorkDays == 0) return 0;
                        return Math.Round(selector(x.ES), 3);
                    });
                }
                else
                {
                    //if attaendance qty code then get this executed
                    // ❗ Fallback: use PrsDay / WorkDays
                    totalQty = filtered.Sum(x =>
                    {
                        if (x.ES.WorkDays == 0) return 0;
                        return Math.Round(x.ES.PrsDay / x.ES.WorkDays, 3);
                    });
                }

                // ----------------------------------------------
                // Prepare Output DTO
                // ----------------------------------------------
                decimal totalPrsDay = filtered.Sum(x => x.ES.PrsDay);

                var final = new OrderItemAttendanceDTO
                {
                    Id = filtered.First().OIM_E.OIM.Id,
                    OrderItemId = filtered.First().OIM_E.OIM.OrderItemId,
                    OrderId = filtered.First().OIM_E.OIM.OrderId,
                    TotalQty = totalQty,
                    TotalAttendacePrsDays = totalPrsDay
                };

                result.Data = new List<OrderItemAttendanceDTO> { final };
                result.IsSuccessful = true;
                result.Message = "Success";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed: " + ex.Message;
            }

            return result;
        }


        //public async Task<ApiResult<List<OrderItemAttendanceDTO>>> GetOrderItemsIdAsync(
        //        int orderItemId,
        //        string fromDate,
        //        string toDate)
        //{
        //    var result = new ApiResult<List<OrderItemAttendanceDTO>>();

        //    try
        //    {
        //        DateTime start = DateTime.Parse(fromDate);
        //        DateTime end = DateTime.Parse(toDate);

        //        // Load raw data
        //        var rawItems = await _context.OrderItemEmpMappings
        //            .Join(_context.Employees, OIM => OIM.EmpId, E => E.Id, (OIM, E) => new { OIM, E })
        //            .Join(_context.EmployeeSalaries, OIM_E => OIM_E.OIM.EmpId, ES => ES.EmpId,
        //                (OIM_E, ES) => new { OIM_E, ES })
        //            .Where(x =>
        //                x.OIM_E.OIM.IsActive == true &&
        //                x.OIM_E.E.IsActive == true &&
        //                x.ES.IsActive &&
        //                x.OIM_E.OIM.OrderItemId == orderItemId
        //            )
        //            .ToListAsync();

        //        // Filter date range
        //        var filtered = rawItems.Where(x =>
        //        {
        //            int monthNum = MonthStringToNumber(x.ES.SalMonth);
        //            DateTime salaryDate = new DateTime(x.ES.SalYear, monthNum, 1);

        //            return salaryDate >= new DateTime(start.Year, start.Month, 1) &&
        //                   salaryDate <= new DateTime(end.Year, end.Month, 1);
        //        }).ToList();

        //        if (!filtered.Any())
        //        {
        //            result.Data = new List<OrderItemAttendanceDTO>();
        //            result.IsSuccessful = false;
        //            result.Message = "No salary data found";
        //            return result;
        //        }

        //        decimal totalQty = 0;
        //        var itemTypeCode = "";
        //        var itemTypeId = _context.OrderItems.Where(w => w.Id == orderItemId && w.IsActive).Select(s => s.ItemTypeId).FirstOrDefault();
        //        if (itemTypeId > 0)
        //        {
        //            itemTypeCode = _context.ItemTypeMasters.Where(w => w.IsActive == true && w.Id == itemTypeId).Select(s => s.Code).FirstOrDefault();
        //            if (itemTypeCode != null && itemTypeCode != "")
        //            {
        //                if (itemTypeCode == "BSC")
        //                {
        //                    // ⭐ CALCULATE QTY INSTEAD OF USING DB QTY ⭐
        //                    totalQty = filtered.Sum(x =>
        //                    {
        //                        if (x.ES.WorkDays == 0) return 0; // prevent divide by zero

        //                        decimal qty = x.ES.Basic;

        //                        // Round to 3 decimal places
        //                        return Math.Round(qty, 3);
        //                    });
        //                }
        //                else 
        //                {

        //                }
        //            }
        //        }
        //        else
        //        {
        //            // ⭐ CALCULATE QTY INSTEAD OF USING DB QTY ⭐
        //            totalQty = filtered.Sum(x =>
        //            {
        //                if (x.ES.WorkDays == 0) return 0; // prevent divide by zero

        //                decimal qty = x.ES.PrsDay / x.ES.WorkDays;

        //                // Round to 3 decimal places
        //                return Math.Round(qty, 3);
        //            });
        //        }

        //        decimal totalPrsDay = filtered.Sum(x => x.ES.PrsDay);
        //        var final = new OrderItemAttendanceDTO
        //        {
        //            Id = filtered.First().OIM_E.OIM.Id,
        //            OrderItemId = filtered.First().OIM_E.OIM.OrderItemId,
        //            OrderId = filtered.First().OIM_E.OIM.OrderId,
        //            TotalQty = totalQty,
        //            TotalAttendacePrsDays = totalPrsDay
        //        };

        //        result.Data = new List<OrderItemAttendanceDTO> { final };
        //        result.IsSuccessful = true;
        //        result.Message = "Success";
        //    }
        //    catch (Exception ex)
        //    {
        //        result.IsSuccessful = false;
        //        result.Message = "Failed: " + ex.Message;
        //    }

        //    return result;
        //}





        private int MonthStringToNumber(string month)
        {
            return month.ToUpper() switch
            {
                "JANUARY" => 1,
                "FEBRUARY" => 2,
                "MARCH" => 3,
                "APRIL" => 4,
                "MAY" => 5,
                "JUNE" => 6,
                "JULY" => 7,
                "AUGUST" => 8,
                "SEPTEMBER" => 9,
                "OCTOBER" => 10,
                "NOVEMBER" => 11,
                "DECEMBER" => 12,
                _ => 0
            };
        }


        //dashboard for order billing and payment advice.
        public async Task<ApiResult<SalaryDashboardResponse>> GetSalaryDashboardAsync(SalaryDashboardFilters filter)
        {
            var apiResult = new ApiResult<SalaryDashboardResponse>();

            int fromMonth, fromYear, toMonth, toYear;

            #region Salary Period Resolution

            if (filter.ThisMonth)
            {
                var now = DateTime.Now;
                fromMonth = toMonth = now.Month;
                fromYear = toYear = now.Year;
            }
            else if (filter.LastMonth)
            {
                var last = DateTime.Now.AddMonths(-1);
                fromMonth = toMonth = last.Month;
                fromYear = toYear = last.Year;
            }
            else if (filter.FinancialYear)
            {
                var now = DateTime.Now;
                fromYear = now.Month >= 4 ? now.Year : now.Year - 1;
                fromMonth = 4;
                toMonth = 3;
                toYear = fromYear + 1;
            }
            else if (!string.IsNullOrEmpty(filter.FromMonth)
               && !string.IsNullOrEmpty(filter.ToMonth)
               && filter.FromYear.HasValue
               && filter.ToYear.HasValue)
            {
                // 🔹 Parse numeric months instead of month names
                fromMonth = int.Parse(filter.FromMonth);
                toMonth = int.Parse(filter.ToMonth);
                fromYear = filter.FromYear.Value;
                toYear = filter.ToYear.Value;
            }
            else
            {
                apiResult.IsSuccessful = false;
                apiResult.Message = "Invalid salary period filter";
                return apiResult;
            }

            #endregion

            // 🔹 Base Query: Filter by YEAR only in SQLs
            var baseQuery = _context.EmployeeSalaries
                .Join(_context.Employees, es => es.EmpId, e => e.Id, (es, e) => new { es, e })
                .Join(_context.Departments, ee => ee.e.DeptId, d => d.Id, (ee, d) => new { ee.es, ee.e, d })
                .Where(x => x.es.IsActive == true && x.e.IsActive == true && x.d.IsActive == true);

            if (filter.DepartmentId.HasValue && filter.DepartmentId > 0)
                baseQuery = baseQuery.Where(x => x.e.DeptId == filter.DepartmentId);

            if (filter.EmpId.HasValue && filter.EmpId > 0)
                baseQuery = baseQuery.Where(x => x.e.Id == filter.EmpId);

            // 🔹 Filter by year only in SQL to reduce dataset
            baseQuery = baseQuery.Where(x =>
                (x.es.SalYear >= fromYear && x.es.SalYear <= toYear));

            // 🔹 Fetch into memory for month filtering (EF cannot parse string month)
            var data = await baseQuery.ToListAsync();

            // 🔹 Month Filtering in memory
            data = data.Where(x =>
            {
                int monthNo = GetMonthNumber(x.es.SalMonth);
                int year = x.es.SalYear;

                bool afterStart = year > fromYear || (year == fromYear && monthNo >= fromMonth);
                bool beforeEnd = year < toYear || (year == toYear && monthNo <= toMonth);

                return afterStart && beforeEnd;
            }).ToList();

            // 🔹 Summary
            var summary = new SalaryDashboardSummary
            {
                TotalGrossSalary = data.Sum(x => x.es.GrossAmt),
                TotalNetSalary = data.Sum(x => x.es.PaidAmt),
                TotalPFEmployee = data.Sum(x => x.es.PF_Employee),
                TotalPFEmployer = data.Sum(x => x.es.PF_Employer),
                TotalESICEmployee = data.Sum(x => x.es.ESIC_Employee),
                TotalESICEmployer = data.Sum(x => x.es.ESIC_Employer),
                TotalTDS = data.Sum(x => x.es.TDS),
                TotalProfessionalTax = data.Sum(x => x.es.ProTax_Deduction ?? 0),
                TotalDeductions = data.Sum(x => x.es.Total_Deduction)
            };

            // 🔹 Pagination
            int totalRecords = data.Count;
            int skip = (filter.PageNumber - 1) * filter.PageSize;
            var pagedData = data
                .OrderBy(x => x.e.EmpCode)
                .Skip(skip)
                .Take(filter.PageSize)
                .Select(x => new SalaryDashboardRow
                {
                    EmpId = x.e.Id,
                    EmpCode = x.e.EmpCode,
                    EmployeeName = x.e.EmpName,
                    SalMonth = x.es.SalMonth,
                    SalYear = x.es.SalYear,
                    GrossSalary = x.es.GrossAmt,
                    NetSalary = x.es.PaidAmt,
                    PFEmployee = x.es.PF_Employee,
                    PFEmployer = x.es.PF_Employer,
                    ESICEmployee = x.es.ESIC_Employee,
                    ESICEmployer = x.es.ESIC_Employer,
                    TDS = x.es.TDS,
                    ProfessionalTax = x.es.ProTax_Deduction ?? 0
                }).ToList();

            apiResult.IsSuccessful = pagedData.Any();
            apiResult.Message = pagedData.Any() ? "Success" : "No data found";
            apiResult.Data = new SalaryDashboardResponse
            {
                Summary = summary,
                Details = pagedData,
                TotalRecords = totalRecords,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };

            return apiResult;
        }


        private static int GetMonthNumber(string monthName)
        {
            return DateTime.ParseExact(
                monthName,
                "MMMM",
                CultureInfo.InvariantCulture
            ).Month;
        }

    }
}
