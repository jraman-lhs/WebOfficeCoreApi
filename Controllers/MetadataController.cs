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
    public class MetadataController : ControllerBase
    {
        private readonly IConfiguration _config;

        public MetadataController(IConfiguration config)
        {
            _config = config;
        }




        // ---------------- GET ALL TABLES ----------------
        [HttpGet("tables")]
        public async Task<IActionResult> GetAllTables()
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

            string sql = @"
                SELECT TABLE_NAME
                FROM INFORMATION_SCHEMA.TABLES
                WHERE TABLE_TYPE = 'BASE TABLE'
                ORDER BY TABLE_NAME;
            ";

            var tables = await conn.QueryAsync<string>(sql);
            return Ok(tables);
        }











        [HttpGet("{table}")]
        public async Task<IActionResult> GetTableMetadata(string table)
        {
            using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));

            string sql = @"
    SELECT 
        c.COLUMN_NAME AS ColumnName,
        c.DATA_TYPE AS DataType,
        c.IS_NULLABLE AS IsNullable,
        c.CHARACTER_MAXIMUM_LENGTH AS MaxLength,
        CASE WHEN k.COLUMN_NAME IS NOT NULL THEN 1 ELSE 0 END AS IsPrimaryKey,
        cu.TABLE_NAME AS ForeignTable,
        cu.COLUMN_NAME AS ForeignColumn
    FROM INFORMATION_SCHEMA.COLUMNS c
    LEFT JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE k 
        ON c.TABLE_NAME = k.TABLE_NAME 
        AND c.COLUMN_NAME = k.COLUMN_NAME
        AND k.CONSTRAINT_NAME IN (
            SELECT CONSTRAINT_NAME 
            FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS 
            WHERE CONSTRAINT_TYPE = 'PRIMARY KEY'
        )
    LEFT JOIN INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS rc
        ON rc.CONSTRAINT_NAME = (
            SELECT fk.CONSTRAINT_NAME 
            FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE fk
            WHERE fk.TABLE_NAME = c.TABLE_NAME AND fk.COLUMN_NAME = c.COLUMN_NAME
        )
    LEFT JOIN INFORMATION_SCHEMA.CONSTRAINT_COLUMN_USAGE cu
        ON rc.UNIQUE_CONSTRAINT_NAME = cu.CONSTRAINT_NAME
    WHERE c.TABLE_NAME = @Table
    ORDER BY c.ORDINAL_POSITION;
    ";

            var data = await conn.QueryAsync(sql, new { Table = table });

            return Ok(data);
        }

    }
}
