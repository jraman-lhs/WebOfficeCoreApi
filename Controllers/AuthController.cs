using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _um;
        private readonly RoleManager<IdentityRole> _rm;
        private readonly ApplicationDbContext _db;
        private readonly ICurrentUserService _cus;

        public AuthController(UserManager<ApplicationUser> um,
                              RoleManager<IdentityRole> rm,
                              ApplicationDbContext db,
                              ICurrentUserService cus)
        {
            _um = um; _rm = rm; _db = db; _cus = cus;
        }

        [Authorize(Policy = "ManageUsersPolicy")]
        [HttpPost("create-user")]
        public async Task<IActionResult> CreateUser(RegisterVM model)
        {
            var me = _cus.UserId;
            var u = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                CreatedBy = me,
                CreatedAt = DateTime.UtcNow
            };

            var res = await _um.CreateAsync(u, model.Password);
            if (!res.Succeeded)
                return BadRequest(new ApiResponse<string>(false, "User creation failed", null, res.Errors.Select(e => e.Description)));

            _db.AuditLogs.Add(new AuditLog
            {
                EntityName = "User",
                Action = "Create",
                UserId = me,
                Details = $"Created user {u.Id}"
            });
            await _db.SaveChangesAsync();

            return Ok(new ApiResponse<string>(true, "User created successfully", u.Id));
        }

        [Authorize(Policy = "ManageUsersPolicy")]
        [HttpPut("update-user/{id}")]
        public async Task<IActionResult> UpdateUser(string id, UpdateUserVM m)
        {
            var u = await _um.FindByIdAsync(id);
            if (u == null || u.IsDeleted)
                return NotFound(new ApiResponse<string>(false, "User not found"));

            u.FirstName = m.FirstName;
            u.LastName = m.LastName;
            u.Email = m.Email;
            u.UserName = m.Email;
            u.ModifiedBy = _cus.UserId;
            u.ModifiedAt = DateTime.UtcNow;

            var res = await _um.UpdateAsync(u);
            if (!res.Succeeded)
                return BadRequest(new ApiResponse<string>(false, "Update failed", null, res.Errors));

            _db.AuditLogs.Add(new AuditLog
            {
                EntityName = "User",
                Action = "Update",
                UserId = _cus.UserId,
                Details = $"Updated user {id}"
            });
            await _db.SaveChangesAsync();

            return Ok(new ApiResponse<string>(true, "User updated successfully", u.Id));
        }

        [Authorize(Policy = "ManageUsersPolicy")]
        [HttpDelete("delete-user/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var u = await _um.FindByIdAsync(id);
            if (u == null || u.IsDeleted)
                return NotFound(new ApiResponse<string>(false, "User not found"));

            u.IsDeleted = true;
            u.ModifiedBy = _cus.UserId;
            u.ModifiedAt = DateTime.UtcNow;

            await _um.UpdateAsync(u);

            _db.AuditLogs.Add(new AuditLog
            {
                EntityName = "User",
                Action = "SoftDelete",
                UserId = _cus.UserId,
                Details = $"Soft-deleted {id}"
            });
            await _db.SaveChangesAsync();

            return Ok(new ApiResponse<string>(true, "User soft-deleted successfully", id));
        }

        [Authorize(Policy = "ManageUsersPolicy")]
        [HttpGet("list-users")]
        public IActionResult ListUsers([FromQuery] int page = 1, [FromQuery] int size = 10, [FromQuery] string search = null)
        {
            var q = _um.Users.Where(u => !u.IsDeleted);
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(u => u.Email.Contains(search) || u.FirstName.Contains(search));

            var total = q.Count();
            var users = q.Skip((page - 1) * size).Take(size)
                .Select(u => new
                {
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.CreatedAt,
                    u.CreatedBy,
                    u.ModifiedAt,
                    u.ModifiedBy
                }).ToList();

            var result = new { total, page, size, users };
            return Ok(new ApiResponse<object>(true, "User list fetched successfully", result));
        }

        [Authorize(Policy = "ManageRolesPolicy")]
        [HttpPost("create-role")]
        public async Task<IActionResult> CreateRole([FromBody] string name)
        {
            if (await _rm.RoleExistsAsync(name))
                return BadRequest(new ApiResponse<string>(false, "Role already exists"));

            var r = await _rm.CreateAsync(new IdentityRole(name));
            return r.Succeeded
                ? Ok(new ApiResponse<string>(true, "Role created successfully"))
                : BadRequest(new ApiResponse<string>(false, "Failed to create role", null, r.Errors));
        }

        [Authorize(Policy = "ManageRolesPolicy")]
        [HttpGet("list-roles")]
        public IActionResult ListRoles()
        {
            var roles = _rm.Roles.Select(r => new { r.Id, r.Name }).ToList();
            return Ok(new ApiResponse<object>(true, "Role list fetched successfully", roles));
        }

        [Authorize(Policy = "ManageRolesPolicy")]
        [HttpPut("update-role/{id}")]
        public async Task<IActionResult> UpdateRole(string id, [FromBody] string name)
        {
            var r = await _rm.FindByIdAsync(id);
            if (r == null)
                return NotFound(new ApiResponse<string>(false, "Role not found"));

            r.Name = name;
            var res = await _rm.UpdateAsync(r);
            return res.Succeeded
                ? Ok(new ApiResponse<string>(true, "Role updated successfully"))
                : BadRequest(new ApiResponse<string>(false, "Failed to update role", null, res.Errors));
        }

        [Authorize(Policy = "ManageRolesPolicy")]
        [HttpDelete("delete-role/{id}")]
        public async Task<IActionResult> DeleteRole(string id)
        {
            var r = await _rm.FindByIdAsync(id);
            if (r == null)
                return NotFound(new ApiResponse<string>(false, "Role not found"));

            var res = await _rm.DeleteAsync(r);
            return res.Succeeded
                ? Ok(new ApiResponse<string>(true, "Role deleted successfully"))
                : BadRequest(new ApiResponse<string>(false, "Failed to delete role", null, res.Errors));
        }

        [Authorize(Policy = "ManageUsersPolicy")]
        [HttpPost("assign-role")]
        public async Task<IActionResult> AssignRoles(RoleAssignVM m)
        {
            var u = await _um.FindByIdAsync(m.UserId);
            if (u == null)
                return NotFound(new ApiResponse<string>(false, "User not found"));

            await _um.AddToRolesAsync(u, m.Roles);
            return Ok(new ApiResponse<string>(true, "Roles assigned successfully"));
        }

        [Authorize(Policy = "ManageUsersPolicy")]
        [HttpPost("remove-role")]
        public async Task<IActionResult> RemoveRoles(RoleAssignVM m)
        {
            var u = await _um.FindByIdAsync(m.UserId);
            if (u == null)
                return NotFound(new ApiResponse<string>(false, "User not found"));

            await _um.RemoveFromRolesAsync(u, m.Roles);
            return Ok(new ApiResponse<string>(true, "Roles removed successfully"));
        }
    }
}
