using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class OrderService :IOrderService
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
        public OrderService(ApplicationDbContext context,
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

        public Task<ApiResult> AddOrderMasterAsync(List<OrderDTO> models)
        {
            throw new NotImplementedException();
        }

        public Task<ApiResult> DeleteOrderMasterAsync(List<OrderDTO> models)
        {
            throw new NotImplementedException();
        }

        //public Task<ApiResult<PagedResult<OrderDTO>>> GetOrderMasterListAsync(int? deptId, string month, int year, int pageNumber, int pageSize, string empName, string searchEmpCode, string searchOrderType, string searchRate, string searchOrderNo, string searchOrderItemNo)
        //{
        //    throw new NotImplementedException();
        //}

        public Task<ApiResult<PagedResult<OrderDTO>>> GetOrderMasterListAsync(int? deptId, string month, int year, int pageNumber, int pageSize, int? componyId, int? clientId, string searchOrderType, string searchRate, string searchOrderNo, string searchOrderItemNo, string vendorId)
        {
            throw new NotImplementedException();
        }

        public Task<ApiResult> UpdateOrderMasterAsync(List<OrderDTO> models)
        {
            throw new NotImplementedException();
        }


 //       public async Task<ApiResult<PagedResult<DoWoMasterDTO>>> GetOrderMasterListAsync(
 //   int? deptId, string month, int year, int pageNumber, int pageSize,
 //int? componyId, int? clientId, string? searchOrderType, string? searchRate, string? searchOrderNo, string? searchOrderItemNo, int? vendorId)
 //       {
 //           var apiResult = new ApiResult<PagedResult<DoWoMasterDTO>>();

 //           var query = _context.Orders
 //                .Include(w => w.OrderItems)
 //                .Join(_context.Departments, O => O.Id, D => D.Id, (O, D) => new { O, D })
 //                .Join(_context.CompanyMasters, O_D => O_D.O.CompanyId, CM => CM.Id, (O_D, C) => new { O_D, C })
 //               .AsQueryable();

 //           // 🔍 Filters

 //           if (deptId.HasValue && deptId > 0)
 //               query = query.Where(w => w.O_D.O.DeptId == deptId);

 //           if (componyId.HasValue && componyId > 0)
 //               query = query.Where(w => w.O_D.O.CompanyId == componyId);


 //           if (clientId.HasValue && clientId > 0)
 //               query = query.Where(w => w.O_D.O.ClientId == clientId);

 //           if (vendorId.HasValue && vendorId > 0)
 //               query = query.Where(w => w.O_D.O.VendorId == vendorId);


 //           if (!string.IsNullOrEmpty(searchOrderType))
 //               query = query.Where(w => w.O_D.O.OrderType.Contains(searchOrderType));

 //           if (!string.IsNullOrEmpty(searchRate) && decimal.TryParse(searchRate, out var rateValue))
 //               query = query.Where(w => w.O_D.O.Rate == rateValue);


 //           if (!string.IsNullOrEmpty(searchOrderNo))
 //               query = query.Where(w => w.O_D.O.OrderNo == searchOrderNo);

 //           if (!string.IsNullOrEmpty(searchOrderItemNo))
 //               query = query.Where(w => w.O_D.O.OrderItems.Where(w => w.ItemNo).OrderItemNo.Contains(searchOrderItemNo));

 //           var totalRecords = await query.CountAsync();

 //           var data = await query
 //               .OrderBy(w => w.WO.Id)
 //               .Skip((pageNumber - 1) * pageSize)
 //               .Take(pageSize)
 //               .Select(s => new DoWoMasterDTO
 //               {
 //                   Id = s.WO.Id,
 //                   EmpCode = s.E.EmpCode,
 //                   EmpName = s.E.EmpName,
 //                   EmpId = s.E.Id,
 //                   OrderType = s.WO.OrderType,
 //                   OrderNo = s.WO.OrderNo,
 //                   OrderItemNo = s.WO.OrderItemNo,
 //                   Rate = s.WO.Rate,
 //                   ValidFrom = s.WO.ValidFrom,
 //                   ValidTo = s.WO.ValidTo,
 //                   CreatedBy = _context.Users.Where(w => w.Id == s.WO.CreatedBy).Select(u => u.UserName).FirstOrDefault(),
 //                   CreatedDate = s.WO.CreatedDate,
 //                   UpdatedBy = _context.Users.Where(w => w.Id == s.WO.UpdatedBy).Select(u => u.UserName).FirstOrDefault(),
 //                   UpdatedDate = s.WO.UpdatedDate,
 //                   IsActive = s.WO.IsActive
 //               })
 //               .ToListAsync();

 //           apiResult.Data = new PagedResult<DoWoMasterDTO>
 //           {
 //               Items = data,
 //               PageNumber = pageNumber,
 //               PageSize = pageSize,
 //               TotalRecords = totalRecords
 //           };

 //           apiResult.IsSuccessful = data.Count > 0;
 //           apiResult.Message = apiResult.IsSuccessful ? "Success" : "No Data found.";

 //           return apiResult;
 //       }






    }
}
