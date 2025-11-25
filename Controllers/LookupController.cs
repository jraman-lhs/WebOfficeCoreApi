using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LHS_WEB_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class LookupController : ControllerBase
    {
        private readonly IConfiguration _config;

        public LookupController(IConfiguration config)
        {
            _config = config;
        }

        [HttpGet("{table}")]
        public async Task<IActionResult> GetLookup(string table)
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

            // ⬅️ 1. Get all column names for the table
            var columns = await conn.QueryAsync<string>(@"
        SELECT COLUMN_NAME
        FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME = @Table AND TABLE_SCHEMA = 'dbo'",
                new { Table = table });

            if (!columns.Any())
                return BadRequest($"Table '{table}' does not exist.");

            bool hasName = columns.Contains("Name");
            bool hasCode = columns.Contains("Code");

            // ⬅️ 2. Build dynamic SELECT text column
            string displayColumn;

            if (hasName && hasCode)
                displayColumn = "Name + ' (' + Code + ')'  AS Text";   // Name (Code)
            else if (hasName)
                displayColumn = "Name AS Text";
            else if (hasCode)
                displayColumn = "Code AS Text";
            else
            {
                // pick first nvarchar/varchar column as display
                string col = await conn.QueryFirstOrDefaultAsync<string>(@"
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = @Table 
              AND TABLE_SCHEMA = 'dbo'
              AND DATA_TYPE IN ('nvarchar','varchar')
            ORDER BY ORDINAL_POSITION",
                    new { Table = table });

                displayColumn = string.IsNullOrEmpty(col) ? "CAST(Id AS NVARCHAR) AS Text" : $"{col} AS Text";
            }

            // ⬅️ 3. Final SQL (Id + dynamic display column)
            string sql = $@"
        SELECT Id, {displayColumn}
        FROM [{table}]
        WHERE (CASE 
                 WHEN EXISTS(SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
                             WHERE TABLE_NAME = @Table AND COLUMN_NAME = 'IsActive') 
                 THEN IsActive 
                 ELSE 1 
               END) = 1
        ORDER BY Text";

            var data = await conn.QueryAsync(sql, new { Table = table });

            return Ok(data);
        }

    }
}
