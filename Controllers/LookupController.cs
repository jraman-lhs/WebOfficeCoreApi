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

            // Fetch column names in lowercase to avoid case sensitivity issues
            var columns = (await conn.QueryAsync<string>(@"
                SELECT COLUMN_NAME
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = @Table AND TABLE_SCHEMA = 'dbo'
            ", new { Table = table }))
                    .Select(c => c.ToLower())     // Convert everything to lowercase
                    .ToList();

            if (!columns.Any())
                return BadRequest($"Table '{table}' does not exist.");

            string displayColumn = "";

            // -------------------------------
            // 1️⃣ Custom rules (case-insensitive)
            // -------------------------------

            if (columns.Contains("itemno") && columns.Contains("itemcode") && columns.Contains("description"))
            {
                displayColumn = "ISNULL(ItemNo,'') + ' | ' + ISNULL(ItemCode,'') + ' | ' + ISNULL(Description,'') AS Text";
            }
            else if (columns.Contains("name") && columns.Contains("code") && columns.Contains("description"))
            {
                displayColumn = "ISNULL(Name,'') + ' | ' + ISNULL(Code,'') + ' | ' + ISNULL(Description,'') AS Text";
            }
            else if (columns.Contains("name") && columns.Contains("code"))
            {
                displayColumn = "ISNULL(Name,'') + ' (' + ISNULL(Code,'') + ')' AS Text";
            }
            else if (columns.Contains("empname") && columns.Contains("empcode"))
            {
                displayColumn = "ISNULL(EmpName,'') + ' (' + ISNULL(EmpCode,'') + ')' AS Text";
            }
            else if (columns.Contains("name"))
            {
                displayColumn = "ISNULL(Name,'') AS Text";
            }
            else if (columns.Contains("code"))
            {
                displayColumn = "ISNULL(Code,'') AS Text";
            }
            else
            {
                // fallback → first NVARCHAR/VARCHAR column
                string col = await conn.QueryFirstOrDefaultAsync<string>(@"
                        SELECT COLUMN_NAME
                        FROM INFORMATION_SCHEMA.COLUMNS
                        WHERE TABLE_NAME = @Table 
                          AND DATA_TYPE IN ('nvarchar','varchar')
                        ORDER BY ORDINAL_POSITION
                    ", new { Table = table });

                            displayColumn = string.IsNullOrEmpty(col)
                                ? "CAST(Id AS NVARCHAR) AS Text"
                                : $"ISNULL([{col}], '') AS Text";
                        }   

            // -------------------------------
            // 2️⃣ Final SQL
            // -------------------------------
            string sql = $@"
                SELECT Id, {displayColumn}
                FROM [{table}]
                WHERE 
                    CASE 
                        WHEN EXISTS (
                            SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
                            WHERE TABLE_NAME = @Table AND COLUMN_NAME = 'IsActive'
                        ) 
                        THEN IsActive 
                        ELSE 1 
                    END = 1
                ORDER BY Text
            ";

            var data = await conn.QueryAsync(sql, new { Table = table });

            return Ok(data);
        }



        //[HttpGet("{table}")]
        //public async Task<IActionResult> GetLookup(string table)
        //{
        //    using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

        //    var columns = (await conn.QueryAsync<string>(@"
        //        SELECT COLUMN_NAME
        //        FROM INFORMATION_SCHEMA.COLUMNS
        //        WHERE TABLE_NAME = @Table AND TABLE_SCHEMA = 'dbo'
        //    ", new { Table = table })).ToList();

        //    if (!columns.Any())
        //        return BadRequest($"Table '{table}' does not exist.");

        //    // -------------------------------
        //    // 1️⃣ Custom rules for common tables
        //    // -------------------------------
        //    string displayColumn = "";

        //    // RULE: If Item table → combine ItemNo + ItemCode + Description
        //    if (columns.Contains("ItemNo") && columns.Contains("ItemCode") && columns.Contains("Description"))
        //    {
        //        displayColumn = "ItemNo + ' | ' + ItemCode + ' | ' + Description AS Text";
        //    }
        //    // RULE: If master table with Name + Code + Description
        //    else if (columns.Contains("Name") && columns.Contains("Code") && columns.Contains("Description"))
        //    {
        //        displayColumn = "Name + ' | ' + Code + ' | ' + Description AS Text";
        //    }
        //    // RULE: Name + Code
        //    else if (columns.Contains("Name") && columns.Contains("Code"))
        //    {
        //        displayColumn = "Name + ' (' + Code + ')' AS Text";
        //    }
        //    // RULE: EMPName + EMPCode
        //    else if (columns.Contains("EmpName") && columns.Contains("EmpCode"))
        //    {
        //        displayColumn = "EmpName + ' (' + EmpCode + ')' AS Text";
        //    }
        //    // RULE: Only Name
        //    else if (columns.Contains("Name"))
        //    {
        //        displayColumn = "Name AS Text";
        //    }
        //    // RULE: Only Code
        //    else if (columns.Contains("Code"))
        //    {
        //        displayColumn = "Code AS Text";
        //    }
        //    else
        //    {
        //        // Pick first nvarchar/varchar column
        //        string col = await conn.QueryFirstOrDefaultAsync<string>(@"
        //                    SELECT COLUMN_NAME
        //                    FROM INFORMATION_SCHEMA.COLUMNS
        //                    WHERE TABLE_NAME = @Table 
        //                      AND DATA_TYPE IN ('nvarchar','varchar')
        //                    ORDER BY ORDINAL_POSITION
        //                ", new { Table = table });

        //                        displayColumn = string.IsNullOrEmpty(col)
        //                            ? "CAST(Id AS NVARCHAR) AS Text"
        //                            : $"{col} AS Text";
        //                    }

        //    // -------------------------------
        //    // 2️⃣ Final SQL
        //    // -------------------------------
        //    string sql = $@"
        //        SELECT Id, {displayColumn}
        //        FROM [{table}]
        //        WHERE 
        //            CASE 
        //                WHEN EXISTS (
        //                    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
        //                    WHERE TABLE_NAME = @Table AND COLUMN_NAME = 'IsActive'
        //                ) 
        //                THEN IsActive 
        //                ELSE 1 
        //            END = 1
        //        ORDER BY Text
        //    ";

        //    var data = await conn.QueryAsync(sql, new { Table = table });

        //    return Ok(data);
        //}


        //[HttpGet("{table}")]
        //public async Task<IActionResult> GetLookup(string table)
        //{
        //    using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

        //    // ⬅️ 1. Get all column names for the table
        //    var columns = await conn.QueryAsync<string>(@"
        //SELECT COLUMN_NAME
        //FROM INFORMATION_SCHEMA.COLUMNS
        //WHERE TABLE_NAME = @Table AND TABLE_SCHEMA = 'dbo'",
        //        new { Table = table });

        //    if (!columns.Any())
        //        return BadRequest($"Table '{table}' does not exist.");

        //    bool hasName = columns.Contains("Name");
        //    bool hasCode = columns.Contains("Code");

        //    // ⬅️ 2. Build dynamic SELECT text column
        //    string displayColumn;

        //    if (hasName && hasCode)
        //        displayColumn = "Name + ' (' + Code + ')'  AS Text";   // Name (Code)
        //    else if (hasName)
        //        displayColumn = "Name AS Text";
        //    else if (hasCode)
        //        displayColumn = "Code AS Text";
        //    else
        //    {
        //        // pick first nvarchar/varchar column as display
        //        string col = await conn.QueryFirstOrDefaultAsync<string>(@"
        //    SELECT COLUMN_NAME
        //    FROM INFORMATION_SCHEMA.COLUMNS
        //    WHERE TABLE_NAME = @Table 
        //      AND TABLE_SCHEMA = 'dbo'
        //      AND DATA_TYPE IN ('nvarchar','varchar')
        //    ORDER BY ORDINAL_POSITION",
        //            new { Table = table });

        //        displayColumn = string.IsNullOrEmpty(col) ? "CAST(Id AS NVARCHAR) AS Text" : $"{col} AS Text";
        //    }

        //    // ⬅️ 3. Final SQL (Id + dynamic display column)
        //    string sql = $@"
        //SELECT Id, {displayColumn}
        //FROM [{table}]
        //WHERE (CASE 
        //         WHEN EXISTS(SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
        //                     WHERE TABLE_NAME = @Table AND COLUMN_NAME = 'IsActive') 
        //         THEN IsActive 
        //         ELSE 1 
        //       END) = 1
        //ORDER BY Text";

        //    var data = await conn.QueryAsync(sql, new { Table = table });

        //    return Ok(data);
        //}

    }
}
