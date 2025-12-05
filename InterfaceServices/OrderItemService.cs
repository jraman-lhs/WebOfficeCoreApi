using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class OrderItemService : IOrderItemService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICurrentUserService _appUserService;

        public OrderItemService(
            ApplicationDbContext context,
            ICurrentUserService appUserService)
        {
            _context = context;
            _appUserService = appUserService;
        }

        #region 📌 GET LIST (Paged + Filters)

        public async Task<ApiResult<PagedResult<OrderItemDTO>>> GetOrderItemListAsync(
            int pageNumber,
            int pageSize,
            int? orderId,
            string? searchItemNo,
            string? searchItemCode,
            string? searchName,
            string? searchRate)
        {
            var api = new ApiResult<PagedResult<OrderItemDTO>>();

            var query = _context.OrderItems
                .Where(o => o.IsActive)
                .AsQueryable();

            if (orderId.HasValue && orderId > 0)
                query = query.Where(o => o.OrderId == orderId);

            if (!string.IsNullOrWhiteSpace(searchItemNo))
                query = query.Where(o => o.ItemNo.Contains(searchItemNo));

            if (!string.IsNullOrWhiteSpace(searchItemCode))
                query = query.Where(o => o.ItemCode.Contains(searchItemCode));

            if (!string.IsNullOrWhiteSpace(searchName))
                query = query.Where(o => o.Name.Contains(searchName));

            if (!string.IsNullOrWhiteSpace(searchRate) && decimal.TryParse(searchRate, out decimal rateVal))
                query = query.Where(o => o.Rate == rateVal);

            int totalRecords = await query.CountAsync();

            var data = await query
                .OrderByDescending(o => o.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new OrderItemDTO
                {
                    Id = o.Id,
                    OrderId = o.OrderId,
                    ItemNo = o.ItemNo,
                    ItemCode = o.ItemCode,
                    Name = o.Name,
                    Description = o.Description,
                    Rate = o.Rate,
                    StartDate = o.StartDate,
                    EndDate = o.EndDate,
                    CreatedBy = o.CreatedBy,
                    CreatedDate = o.CreatedDate,
                    UpdatedBy = o.UpdatedBy,
                    UpdatedDate = o.UpdatedDate,
                    IsActive = o.IsActive
                })
                .ToListAsync();

            api.Data = new PagedResult<OrderItemDTO>
            {
                Items = data,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalRecords = totalRecords
            };

            api.IsSuccessful = true;
            api.Message = data.Any() ? "Success" : "No Data found.";

            return api;
        }

        #endregion

        #region 📌 ADD ITEMS

        public async Task<ApiResult> AddOrderItemAsync(List<OrderItemDTO> models)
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
                    var item = new OrderItem
                    {
                        OrderId = model.OrderId,
                        ItemNo = model.ItemNo,
                        ItemCode = model.ItemCode,
                        Name = model.Name,
                        Description = model.Description,
                        Rate = model.Rate,
                        StartDate = model.StartDate,
                        EndDate = model.EndDate,
                        CreatedBy = _appUserService.UserId,
                        CreatedDate = DateTime.Now,
                        IsActive = true
                    };

                    _context.OrderItems.Add(item);
                    addedCount++;
                }

                await _context.SaveChangesAsync();

                result.IsSuccessful = true;
                result.Message = $"{addedCount} Order Item(s) added successfully.";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to add Order Item(s). " + ex.Message;
            }

            return result;
        }

        #endregion

        #region 📌 UPDATE ITEMS

        public async Task<ApiResult> UpdateOrderItemAsync(List<OrderItemDTO> models)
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
                    var existing = await _context.OrderItems
                        .FirstOrDefaultAsync(o => o.Id == model.Id && o.IsActive);

                    if (existing == null)
                        continue;

                    existing.ItemNo = model.ItemNo;
                    existing.ItemCode = model.ItemCode;
                    existing.Name = model.Name;
                    existing.Description = model.Description;
                    existing.Rate = model.Rate;
                    existing.StartDate = model.StartDate;
                    existing.EndDate = model.EndDate;
                    existing.UpdatedBy = _appUserService.UserId;
                    existing.UpdatedDate = DateTime.Now;

                    updatedCount++;
                }

                await _context.SaveChangesAsync();

                result.IsSuccessful = updatedCount > 0;
                result.Message = updatedCount > 0
                    ? $"{updatedCount} Order Item(s) updated successfully."
                    : "No Order Items were updated.";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to update Order Item(s). " + ex.Message;
            }

            return result;
        }

        #endregion

        #region 📌 DELETE ITEMS (Soft Delete)

        public async Task<ApiResult> DeleteOrderItemAsync(List<OrderItemDTO> models)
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
                    var existing = await _context.OrderItems
                        .FirstOrDefaultAsync(o => o.Id == model.Id && o.IsActive);

                    if (existing == null)
                        continue;

                    existing.IsActive = false;
                    existing.UpdatedBy = _appUserService.UserId;
                    existing.UpdatedDate = DateTime.Now;

                    deletedCount++;
                }

                await _context.SaveChangesAsync();

                result.IsSuccessful = deletedCount > 0;
                result.Message = deletedCount > 0
                    ? $"{deletedCount} Order Item(s) deleted successfully."
                    : "No matching Order Items found to delete.";
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to delete Order Item(s). " + ex.Message;
            }

            return result;
        }

        #endregion
    }
}
