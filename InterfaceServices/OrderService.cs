using DocumentFormat.OpenXml.Spreadsheet;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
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
        public async Task<ApiResult<PagedResult<OrderDTO>>> GetOrderMasterListAsync(
                                                            int? deptId,
                                                            string? month,
                                                            int year,
                                                            int pageNumber,
                                                            int pageSize,
                                                            int? companyId,
                                                            int? clientId,
                                                            string? searchOrderType,
                                                            string? searchRate,
                                                            string? searchOrderNo,
                                                            string? searchOrderItemNo)
        {
            var api = new ApiResult<PagedResult<OrderDTO>>();

            var query = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.IsActive)
                .AsQueryable();

            // 🔹 Department filter
            if (deptId.HasValue && deptId > 0)
                query = query.Where(o => o.DeptId == deptId);

            // 🔹 Company filter
            if (companyId.HasValue && companyId > 0)
                query = query.Where(o => o.CompanyId == companyId);

            // 🔹 Client filter
            if (clientId.HasValue && clientId > 0)
                query = query.Where(o => o.ClientId == clientId);

            // 🔹 Order Number search
            if (!string.IsNullOrWhiteSpace(searchOrderNo))
                query = query.Where(o => o.OrderNo.Contains(searchOrderNo));

            // 🔹 Order Type search
            if (!string.IsNullOrWhiteSpace(searchOrderType))
                query = query.Where(o => o.OrderType.Contains(searchOrderType));

            // 🔹 Rate search
            //if (!string.IsNullOrWhiteSpace(searchRate) && decimal.TryParse(searchRate, out decimal rateVal))
            //    query = query.Where(o => o.Rate == rateVal);

            // 🔹 Order Item No search (inside OrderItems)
            if (!string.IsNullOrWhiteSpace(searchOrderItemNo))
                query = query.Where(o => o.OrderItems.Any(i => i.ItemNo.Contains(searchOrderItemNo)));

            // ⭐ Total before pagination
            int total = await query.CountAsync();

            var data = await query
                .OrderByDescending(o => o.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new OrderDTO
                {
                    Id = o.Id,
                    OrderNo = o.OrderNo,
                   // OrderCode = o.OrderCode,
                    OrderType = o.OrderType,
                    DeptId = o.DeptId,
                    VendorId = o.VendorId,
                    CompanyId = o.CompanyId,
                    ClientId = o.ClientId,
                    //Rate = o.Rate,
                    StartDate = o.StartDate,
                    EndDate = o.EndDate,
                    IsActive = o.IsActive,

                    // 🔹 Map order items
                    OrderItems = o.OrderItems
                        .Where(i => i.IsActive)
                        .Select(i => new OrderItemDTO
                        {
                            Id = i.Id,
                            OrderId = i.OrderId,
                            ItemNo = i.ItemNo,
                            ItemCode = i.ItemCode,                           
                            Description = i.Description,
                            Rate = i.Rate,
                            StartDate = i.StartDate,
                            EndDate = i.EndDate,
                            IsActive = i.IsActive
                        }).ToList()

                })
                .ToListAsync();

            // Populate PagedResult
            api.Data = new PagedResult<OrderDTO>
            {
                Items = data,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalRecords = total
            };

            api.IsSuccessful = true;
            api.Message = data.Count > 0 ? "Success" : "No Data Found";

            return api;
        }




        public async Task<ApiResult> AddOrderMasterAsync(OrderDTO model)
        {
            var api = new ApiResult();

            Order entity = new Order
            {
                OrderNo = model.OrderNo,
                //OrderCode = model.OrderCode,
                OrderType = model.OrderType,
                DeptId = model.DeptId,
                VendorId = model.VendorId,
                CompanyId = model.CompanyId,
                ClientId = model.ClientId,
                //Rate = model.Rate,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                CreatedBy = _appUserService.UserId,
                CreatedDate = DateTime.Now,
                IsActive = true
            };

            _context.Orders.Add(entity);
            int res = await _context.SaveChangesAsync();

            api.IsSuccessful = res > 0;
            api.Message = res > 0 ? "Order added successfully." : "Failed to add order.";

            return api;
        }

        public async Task<ApiResult> UpdateOrderMasterAsync(OrderDTO model)
        {
            var api = new ApiResult();

            var entity = await _context.Orders.FindAsync(model.Id);
            if (entity == null)
            {
                api.IsSuccessful = false;
                api.Message = "Order not found.";
                return api;
            }

            entity.OrderNo = model.OrderNo;
            //entity.OrderCode = model.OrderCode;
            entity.OrderType = model.OrderType;
            entity.DeptId = model.DeptId;
            entity.VendorId = model.VendorId;
            entity.CompanyId = model.CompanyId;
            entity.ClientId = model.ClientId;
            //entity.Rate = model.Rate;
            entity.StartDate = model.StartDate;
            entity.EndDate = model.EndDate;
            entity.UpdatedBy = _appUserService.UserId;
            entity.UpdatedDate = DateTime.Now;

            int res = await _context.SaveChangesAsync();

            api.IsSuccessful = res > 0;
            api.Message = res > 0 ? "Order updated successfully." : "Failed to update order.";

            return api;
        }

        public async Task<ApiResult> DeleteOrderMasterAsync(OrderDTO model)
        {
            var api = new ApiResult();

            var entity = await _context.Orders.FindAsync(model.Id);
            if (entity == null)
            {
                api.IsSuccessful = false;
                api.Message = "Order not found.";
                return api;
            }

            entity.IsActive = false;
            entity.UpdatedBy = _appUserService.UserId;
            entity.UpdatedDate = DateTime.Now;

            int res = await _context.SaveChangesAsync();

            api.IsSuccessful = res > 0;
            api.Message = res > 0 ? "Order deleted successfully." : "Failed to delete order.";

            return api;
        }

      



    }
}
