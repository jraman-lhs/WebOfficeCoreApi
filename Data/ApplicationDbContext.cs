using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace LHS_WEB_API.Data
{
    public class ApplicationDbContext:IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }


        public DbSet<EmailOtp> EmailOtps { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<EmployeeBank> EmployeeBanks { get; set; }
        public DbSet<EmployeeDocument> EmployeeDocuments { get; set; }
        public DbSet<EmployeeAttendanceDaily> EmployeeAttendanceDaily { get; set; }
        public DbSet<EmployeeAttendance> EmployeeAttendances { get; set; }
        public DbSet<EmployeeLeaveTransaction> EmployeeLeaveTransactions { get; set; }      
        public DbSet<LeaveTypeMaster> LeaveTypeMasters { get; set; }
        public DbSet<Department> Departments { get; set; }

        public DbSet<SalaryMaster> SalaryMasters { get; set; }
        public DbSet<Company> Companies { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<EmployeeBank> EmployeeBankDetails { get; set; }
        public DbSet<DoWoMaster> DoWoMasters { get; set; }    
        public DbSet<SalaryAdjustment> SalaryAdjustments { get; set; }
        public DbSet<SalarySpecialAllowance> SalarySpecialAllowances { get; set; }
        public DbSet<DocumentMaster> DocumentMaster { get; set; }
        public DbSet<EmpDocWizard> EmpDocWizard { get; set; }
        public DbSet<EmployeeSalary> EmployeeSalaries { get; set; }
        //public DbSet<ProjectType> ProjectTypes { get; set; }
        public DbSet<Project> Projects { get; set; }
        //public DbSet<ProjectUser> ProjectUsers { get; set; }
        public DbSet<EmployeeWODMaster> EmployeeWODMasters { get; set; }
        public DbSet<SalaryMasterTransaction> SalaryMasterTransactions { get; set; }
        public DbSet<ProfessionalTaxSlabMaster> ProfessionalTaxSlabMasters { get; set; }
        public DbSet<ProfessionalTaxMaster> ProfessionalTaxMasters { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<CompanyMaster> CompanyMasters { get; set; }
        public DbSet<ClientMaster> ClientMasters { get; set; }
        public DbSet<PaymentTermMaster> PaymentTermMasters { get; set; }

        public DbSet<OrderBilling> OrderBillings { get; set; }
        public DbSet<OrderBillingItem> OrderBillingItems { get; set; }
        public DbSet<OrderBillingStatus> OrderBillingStatuss { get; set; }
        public DbSet<OrderBillingTransaction> OrderBillingTransactions { get; set; }
        public DbSet<OrderItemEmpMapping> OrderItemEmpMappings { get; set; }
        public DbSet<ItemTypeMaster> ItemTypeMasters { get; set; }
        public DbSet<OrderTypeMaster> OrderTypeMasters { get; set; }
        public DbSet<OrderBillingPayAdviceItem> OrderBillingPayAdviceItems { get; set; }
        public DbSet<OrderBillingPaymentAdvice> OrderBillingPaymentAdvices { get; set; }
        public DbSet<DocumentTemplateMaster> DocumentTemplateMasters { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Rename Identity tables
            modelBuilder.Entity<ApplicationUser>().ToTable("Users");
            modelBuilder.Entity<IdentityRole>().ToTable("Roles");
            modelBuilder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
            modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
            modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
            modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
            modelBuilder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");
        }
    }
}
