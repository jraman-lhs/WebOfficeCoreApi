using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;

namespace LHS_WEB_API.Data
{   
    public class PrdDbContext : DbContext
    {
        public PrdDbContext(DbContextOptions<PrdDbContext> options) : base(options)
        {
        }

        // Define DbSets for this secondary DB
        public DbSet<Employee> Employees { get; set; }
        public DbSet<EmployeeBank> EmployeeBanks { get; set; }
        public DbSet<EmployeeDocument> EmployeeDocuments { get; set; }
        public DbSet<EmployeeAttendanceDaily> EmployeeAttendanceDaily { get; set; }
        public DbSet<EmployeeAttendance> EmployeeAttendances { get; set; }



        //protected override void OnModelCreating(ModelBuilder modelBuilder)
        //{
        //    base.OnModelCreating(modelBuilder);

        //    // Optional: configure entity mappings
        //}
    }
}
