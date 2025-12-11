using DocumentFormat.OpenXml.Office2010.Excel;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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
                    BillAmount = s.Q.BillAmount,
                    GstAmount = s.Q.GstAmount,
                    CGSTAmount = s.Q.CGSTAmount,
                    SGSTAmount = s.Q.SGSTAmount,
                    IGSTAmount = s.Q.IGSTAmount,
                    CGSTPerc = s.Q.CGSTPerc,
                    SGSTPerc = s.Q.SGSTPerc,
                    IGSTPerc = s.Q.IGSTPerc,

                    StatusCode = s.ST.Name,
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
                            Description = i.Description,
                            Rate = i.Rate,
                            Amount = i.Amount,
                            UOM = i.UOM,
                            Remarks = i.Remarks,
                            CreatedBy = i.CreatedBy,
                            CreatedDate = i.CreatedDate,
                            UpdatedBy = i.UpdatedBy,
                            UpdatedDate = i.UpdatedDate,
                            IsActive = i.IsActive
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

                var billing = new OrderBilling
                {
                    BillNo = (model.BillNo == null || model.BillNo == "") ? billNo : model.BillNo,
                    CompanyId = (int)model.CompanyId,
                    ClientId = (int)model.ClientId,
                    DeptId = (int)model.DeptId,
                    OrderId = (int)model.OrderId,

                    //BillDate = DateTime.Now,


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


        //public async Task<(byte[] FileBytes, string FileName)> ExportOrderBillingTxtFilesAsync(
        //    string Month, int Year, int? deptId = 0)
        //{
        //    Month = Month.ToUpper();

        //    int monthNumber = DateTime.ParseExact(Month, "MMMM", null).Month;

        //    // Selected month date range
        //    var monthStart = new DateTime(Year, monthNumber, 1);
        //    var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        //    //string fileName = $"ORDER BILLING ({Month} {Year}).zip";
        //    string fileName = $"ORDER_BILLING_{Month}_{Year}.txt";

        //    // ----------------------------------------
        //    // 1️⃣ Fetch billing records by overlap
        //    // ----------------------------------------
        //    var billings = await _context.OrderBillings
        //        .Include(x => x.OrderBillingItems)
        //        .Include(x => x.OrderBillingTransactions)
        //        .Join(_context.ClientMasters, o => o.ClientId, c => c.Id, (o, c) => new { o, c })
        //        .Where(x =>
        //            x.o.IsActive == true &&
        //            // Overlap condition
        //            x.o.BillDateFrom <= monthEnd &&
        //            x.o.BillDateTo >= monthStart &&
        //            (deptId == 0 || x.o.DeptId == deptId)
        //        )
        //        .Select(s => new
        //        {
        //            s.o.BillDateFrom,
        //            s.o.BillDateTo,
        //            Client = s.c.Name,
        //            s.o.BillAmount,
        //            s.o.TotalBillingAmount,
        //            s.o.CGSTAmount,
        //            s.o.SGSTAmount,
        //            s.o.CGSTPerc,
        //            s.o.SGSTPerc
        //        })
        //        .OrderBy(s => s.BillDateFrom)
        //        .ToListAsync();

        //    if (!billings.Any())
        //        return (Array.Empty<byte>(), fileName);

        //    // ----------------------------------------
        //    // 2️⃣ Build TXT inside ZIP
        //    // ----------------------------------------
        //    using var ms = new MemoryStream();
        //    using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, true))
        //    {
        //        var sb = new StringBuilder();
        //        string txtName = $"ORDER BILLING {Month} {Year}.txt";

        //        foreach (var b in billings)
        //        {
        //            string billDateStr = b.BillDateFrom.ToString("d-MMM-yy");

        //            string line =
        //                $"{billDateStr}," +
        //                $"\"{b.Client}\",\"\",\"Sale\"," +
        //                $"{-b.BillAmount:0.00},,\"\",\"Manpower Supply\",\"\",\"\",," +
        //                $"{b.TotalBillingAmount:0.00},\"\",\"C Gst {b.CGSTPerc}%\",\"\",\"\",," +
        //                $"{b.CGSTAmount:0.00},\"\",\"S Gst {b.SGSTPerc}%\",\"\",\"\",," +
        //                $"{b.SGSTAmount:0.00},";

        //            sb.AppendLine(line);
        //        }

        //        var entry = archive.CreateEntry(txtName);
        //        await using var writer = new StreamWriter(entry.Open());
        //        await writer.WriteAsync(sb.ToString());
        //    }

        //    return (ms.ToArray(), fileName);
        //}


        //    public async Task<(byte[] FileBytes, string FileName)> ExportOrderBillingTxtFilesAsync(
        //string Month, int Year, int? deptId = 0)
        //    {
        //        Month = Month.ToUpper();
        //        string fileName = $"ORDER BILLING ({Month} {Year}).zip";

        //        // Load Records
        //        var billings = await _context.OrderBillings
        //            .Include(x => x.OrderBillingItems)
        //            .Include(x => x.OrderBillingTransactions)
        //            .Join(_context.ClientMasters, o => o.ClientId, c => c.Id, (o, c) => new { o, c })
        //            .Where(x =>
        //                x.o.IsActive == true &&
        //                x.o.BillDateFrom.Month == DateTime.Parse($"{Month}-01-{Year}").Month &&
        //                                    x.o.BiilDateTo.Month == DateTime.Parse($"{Month}-01-{Year}").Month &&
        //                x.o.BillDate.Year == Year &&
        //                (deptId == 0 || x.o.DeptId == deptId)
        //            )
        //            .Select(s => new
        //            {
        //                s.o.BillDate,
        //                Client = s.c.Name,
        //                s.o.BillAmount,
        //                s.o.TotalBillingAmount,
        //                s.o.CGSTAmount,
        //                s.o.SGSTAmount,
        //                s.o.CGSTPerc,
        //                s.o.SGSTPerc
        //            })
        //            .OrderBy(s => s.BillDate)
        //            .ToListAsync();

        //        if (!billings.Any())
        //            return (Array.Empty<byte>(), fileName);

        //        using var ms = new MemoryStream();
        //        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, true))
        //        {
        //            var sb = new StringBuilder();
        //            string txtName = $"ORDER BILLING {Month} {Year}.txt";

        //            foreach (var b in billings)
        //            {
        //                string billDateStr = b.BillDate.ToString("d-MMM-yy");

        //                // 🔥 EXACT TXT FORMAT YOU PROVIDED
        //                string line =
        //                    $"{billDateStr}," +
        //                    $"\"{b.Client}\",\"\",\"Sale\"," +
        //                    $"{-b.BillAmount:0.00},,\"\",\"Manpower Supply\",\"\",\"\",," +
        //                    $"{b.TotalBillingAmount:0.00},\"\",\"C Gst {b.CGSTPerc}%\",\"\",\"\",," +
        //                    $"{b.CGSTAmount:0.00},\"\",\"S Gst {b.SGSTPerc}%\",\"\",\"\",," +
        //                    $"{b.SGSTAmount:0.00},";

        //                sb.AppendLine(line);
        //            }

        //            // Add file to ZIP
        //            var entry = archive.CreateEntry(txtName);
        //            await using var writer = new StreamWriter(entry.Open());
        //            await writer.WriteAsync(sb.ToString());
        //        }

        //        return (ms.ToArray(), fileName);
        //    }



        //   public async Task<ApiResult<List<OrderItemAttendanceDTO>>> GetOrderItemsIdAsync(
        //int orderItemId,
        //string fromDate,
        //string toDate)
        //   {
        //       var result = new ApiResult<List<OrderItemAttendanceDTO>>();

        //       try
        //       {
        //           DateTime start = DateTime.Parse(fromDate);
        //           DateTime end = DateTime.Parse(toDate);

        //           var items = await _context.OrderItemEmpMappings
        //               .Join(_context.Employees, OIM => OIM.EmpId, E => E.Id, (OIM, E) => new { OIM, E })
        //               .Join(_context.EmployeeSalaries, OIM_E => OIM_E.OIM.EmpId, ES => ES.EmpId, (OIM_E, ES) => new { OIM_E, ES })
        //               .Where(x =>
        //                   x.OIM_E.OIM.IsActive == true &&
        //                   x.OIM_E.E.IsActive == true &&
        //                   x.ES.IsActive &&
        //                   x.ES.SalMonth >= start &&   // Assuming EmployeeSalary has SalDate
        //                   x.ES.SalYear <= end
        //               )
        //               .GroupBy(x => x.OIM_E.OIM.OrderItemId)
        //               .Select(g => new OrderItemAttendanceDTO
        //               {
        //                   Id = g.First().OIM_E.OIM.Id,
        //                   OrderItemId = g.Key,
        //                   OrderId = g.First().OIM_E.OIM.OrderId,
        //                   TotalQty = g.Sum(x => x.ES.Qty),                    // sum of quantity
        //                   TotalAttendacePrsDays = g.Sum(x => x.ES.PresentDays) // sum of present days
        //               })
        //               .ToListAsync();

        //           result.Data = items;
        //           result.IsSuccessful = true;
        //           result.Message = items.Any() ? "Success" : "No Items Found";
        //       }
        //       catch (Exception ex)
        //       {
        //           result.IsSuccessful = false;
        //           result.Message = "Failed to load the attendance items: " + ex.Message;
        //       }

        //       return result;
        //   }



        //   public async Task<ApiResult<List<OrderItemAttendanceDTO>>> GetOrderItemsIdAsync(
        //int orderItemId,
        //string fromDate,
        //string toDate)
        //   {
        //       var result = new ApiResult<List<OrderItemAttendanceDTO>>();

        //       try
        //       {
        //           DateTime start = DateTime.Parse(fromDate);
        //           DateTime end = DateTime.Parse(toDate);

        //           // Fetch required records from DB
        //           var rawItems = await _context.OrderItemEmpMappings
        //               .Join(_context.Employees, OIM => OIM.EmpId, E => E.Id, (OIM, E) => new { OIM, E })
        //               .Join(_context.EmployeeSalaries, OIM_E => OIM_E.OIM.EmpId, ES => ES.EmpId,
        //                   (OIM_E, ES) => new { OIM_E, ES })
        //               .Where(x =>
        //                   x.OIM_E.OIM.IsActive == true &&
        //                   x.OIM_E.E.IsActive == true &&
        //                   x.ES.IsActive &&
        //                   x.OIM_E.OIM.OrderItemId == orderItemId
        //               )
        //               .ToListAsync();

        //           // Filter by month-year inside .NET
        //           var filtered = rawItems.Where(x =>
        //           {
        //               int monthNum = MonthStringToNumber(x.ES.SalMonth);
        //               DateTime salaryDate = new DateTime(x.ES.SalYear, monthNum, 1);

        //               return salaryDate >= new DateTime(start.Year, start.Month, 1) &&
        //                      salaryDate <= new DateTime(end.Year, end.Month, 1);
        //           }).ToList();

        //           // If no data
        //           if (!filtered.Any())
        //           {
        //               result.Data = new List<OrderItemAttendanceDTO>();
        //               result.IsSuccessful = false;
        //               result.Message = "No salary data found for selected range";
        //               return result;
        //           }

        //           // Build final DTO (ONE RESULT)
        //           var final = new OrderItemAttendanceDTO
        //           {
        //               Id = filtered.First().OIM_E.OIM.Id,
        //               OrderItemId = filtered.First().OIM_E.OIM.OrderItemId,
        //               OrderId = filtered.First().OIM_E.OIM.OrderId,
        //               TotalQty = filtered.Sum(x => x.ES.Qty),
        //               TotalAttendacePrsDays = filtered.Sum(x => x.ES.PrsDay)
        //           };

        //           result.Data = new List<OrderItemAttendanceDTO> { final };
        //           result.IsSuccessful = true;
        //           result.Message = "Success";
        //       }
        //       catch (Exception ex)
        //       {
        //           result.IsSuccessful = false;
        //           result.Message = "Failed: " + ex.Message;
        //       }

        //       return result;
        //   }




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
                    { "PF+ESIC", s => s.PF_Employer + s.ESIC_Employer }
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
                    salaryMap.TryGetValue(itemTypeCode.ToUpper(), out var selector))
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





    }
}
