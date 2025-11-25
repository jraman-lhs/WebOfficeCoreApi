using Dapper;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.InterfaceServices;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace LHS_WEB_API.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    [Route("api/[controller]")]
    [ApiController]
    public class DynamicCrudController : ControllerBase
    {      
        private readonly ILogger<EmployeeService> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _env;
        private readonly ICurrentUserService _appUserService;
        private readonly IEmailService _emailService;
  
        private readonly IConfiguration _config;

        public DynamicCrudController(IConfiguration config, ICurrentUserService appUserService)
        {
            _config = config;
            _appUserService = appUserService;
        }

        /// <summary>
        /// Get dynamic data with pagination and search
        /// </summary>
        [HttpGet("{table}")]
        public async Task<IActionResult> Get(
            string table, int page = 1, int pageSize = 10, string? search = null)
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

            // 1️⃣ Get all columns dynamically
            var columns = await conn.QueryAsync<string>(
                "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @Table ORDER BY ORDINAL_POSITION",
                new { Table = table }
            );

            if (!columns.Any())
                return NotFound($"Table '{table}' does not exist or has no columns.");

            var pk = await conn.QueryFirstOrDefaultAsync<string>(@"
                SELECT kcu.COLUMN_NAME
                FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu
                  ON tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
                  AND tc.TABLE_SCHEMA = kcu.TABLE_SCHEMA
                  AND tc.TABLE_NAME = kcu.TABLE_NAME
                WHERE tc.TABLE_NAME = @Table
                  AND tc.TABLE_SCHEMA = @Schema
                  AND tc.CONSTRAINT_TYPE = 'PRIMARY KEY'",
                     new { Table = table, Schema = "dbo" });

            if (string.IsNullOrEmpty(pk))
                return BadRequest($"Table '{table}' does not have a primary key.");



            // 3️⃣ Build dynamic WHERE clause for search
            string whereClause = "";
            if (!string.IsNullOrEmpty(search))
            {
                var concatColumns = string.Join(" + '|' + ", columns);
                whereClause = $"WHERE ({concatColumns}) LIKE '%' + @search + '%'";
            }

            // 4️⃣ Build SQL for pagination
            string sql = $@"
                SELECT {string.Join(",", columns)} 
                FROM [{table}] 
                {whereClause}
                ORDER BY [{pk}]
                OFFSET {(page - 1) * pageSize} ROWS FETCH NEXT {pageSize} ROWS ONLY;

                SELECT COUNT(*) FROM [{table}] {whereClause};
            ";

            using var multi = await conn.QueryMultipleAsync(sql, new { search });

            return Ok(new
            {
                data = multi.Read(),
                total = multi.ReadFirst<int>()
            });
        }





        /// <summary>
        /// Create a new record dynamically
        /// </summary>
        [HttpPost("{table}")]
        public async Task<IActionResult> Create(string table, [FromBody] Dictionary<string, JsonElement> data)
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

            if (!data.Any())
                return BadRequest("No data provided.");

            // Get primary key (identity) column
            var pk = await conn.QueryFirstOrDefaultAsync<string>(@"
        SELECT kcu.COLUMN_NAME
        FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
        JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu
            ON tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
        WHERE tc.TABLE_NAME = @Table AND tc.CONSTRAINT_TYPE = 'PRIMARY KEY'",
                new { Table = table });

            // Remove identity column from insert
            var insertData = data
                .Where(d => !string.Equals(d.Key, pk, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(d => d.Key, d => GetJsonValue(d.Value));

            // ---------------- AUTO-POPULATE SYSTEM COLUMNS ----------------
            insertData["CreatedDate"] = DateTime.Now;
            insertData["CreatedBy"] = _appUserService.UserId; // your current logged-in user      

            if (!insertData.Any())
                return BadRequest("No columns to insert after removing identity.");

            var cols = string.Join(",", insertData.Keys.Select(c => $"[{c}]"));
            var vals = string.Join(",", insertData.Keys.Select(c => $"@{c}"));

            string sql = $"INSERT INTO [{table}] ({cols}) VALUES ({vals}); SELECT CAST(SCOPE_IDENTITY() as int);";

            var id = await conn.ExecuteScalarAsync<int>(sql, insertData);

            return Ok(new { id });
        }


        /// <summary>
        /// Update a record dynamically
        /// </summary>
        [HttpPut("{table}/{id}")]
        public async Task<IActionResult> Update(string table, int id, [FromBody] Dictionary<string, JsonElement> data)
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

            if (!data.Any())
                return BadRequest("No data provided.");

            // Determine primary key dynamically
            var pk = await conn.QueryFirstOrDefaultAsync<string>(@"
                    SELECT kcu.COLUMN_NAME
                    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                    JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu
                        ON tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
                    WHERE tc.TABLE_NAME = @Table AND tc.CONSTRAINT_TYPE = 'PRIMARY KEY'",
                new { Table = table });

            if (string.IsNullOrEmpty(pk))
                return BadRequest("Table must have a primary key for dynamic update.");

            // Remove PK from update dictionary to avoid updating identity column
            var updateData = data
                .Where(d => !string.Equals(d.Key, pk, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(d => d.Key, d => GetJsonValue(d.Value));

            // ---------------- AUTO-UPDATE SYSTEM COLUMNS ----------------
            updateData["UpdatedDate"] = DateTime.Now;
            updateData["UpdatedBy"] = _appUserService.UserId;

            if (!updateData.Any())
                return BadRequest("No columns to update after removing identity.");

            updateData[pk] = id; // Add PK for WHERE clause

            var sets = string.Join(",", updateData.Keys
                .Where(c => !string.Equals(c, pk, StringComparison.OrdinalIgnoreCase))
                .Select(c => $"[{c}]=@{c}"));

            string sql = $"UPDATE [{table}] SET {sets} WHERE [{pk}]=@{pk}";

            await conn.ExecuteAsync(sql, updateData);

            return Ok();
        }


        /// <summary>
        /// Delete a record dynamically
        /// </summary>
        [HttpDelete("{table}/{id}")]
        public async Task<IActionResult> Delete(string table, int id)
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

            // Determine primary key dynamically
            var pk = await conn.QueryFirstOrDefaultAsync<string>(@"
                SELECT kcu.COLUMN_NAME
                FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
                JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu
                    ON tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
                WHERE tc.TABLE_NAME = @Table AND tc.CONSTRAINT_TYPE = 'PRIMARY KEY'",
                new { Table = table });

            if (string.IsNullOrEmpty(pk))
                return BadRequest("Table must have a primary key for dynamic delete.");

            string sql = $"DELETE FROM [{table}] WHERE [{pk}]=@Id";

            await conn.ExecuteAsync(sql, new { Id = id });

            return Ok();
        }

        /// <summary>
        /// Converts JsonElement to native .NET object
        /// </summary>
        private object GetJsonValue(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString()!,
                JsonValueKind.Number => element.TryGetInt32(out int i) ? i :
                                        element.TryGetInt64(out long l) ? l :
                                        element.GetDecimal(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null!,
                JsonValueKind.Array => element.EnumerateArray().Select(GetJsonValue).ToArray(),
                JsonValueKind.Object => element, // nested object, can expand if needed
                _ => element.ToString()!
            };
        }
    

}
}
