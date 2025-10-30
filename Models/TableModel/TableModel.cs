using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Principal;
using System;
using Newtonsoft.Json;

namespace LHS_WEB_API.Models.TableModel
{
    public class TableModel
    {
        #region lhs web office 

        [Table("Candidate")]
        public class Candidate
        {
            [Key]
            public Guid Id { get; set; } = Guid.NewGuid();
            [Required, EmailAddress]
            public string Email { get; set; }
            [Required]
            public string Mobile { get; set; }
            [Required]
            public string FullName { get; set; }
            public string? OTP { get; set; }
            public bool IsEmailVerified { get; set; }
            public bool IsMobileVerified { get; set; }
            public string? ResumeUrl { get; set; }
            public string? ProfileImageUrl { get; set; }
            public string RegistrationStatus { get; set; } = "Pending"; // Pending, Submitted, Approved
            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        }

        [Table("CandidateDetails")]
        public class CandidateDetails
        {
            [Key]
            public Guid Id { get; set; }

            [ForeignKey("Candidate")]
            public Guid CandidateId { get; set; }
            public Candidate Candidate { get; set; }

            // Personal, Education, and Professional Details
            public string? Address { get; set; }
            public string? Qualification { get; set; }
            public string? Skills { get; set; }
            public string? Experience { get; set; }
            public string? AadharNumber { get; set; }

            public string? DocumentsJson { get; set; } // List of uploaded doc paths as JSON

            public DateTime SubmittedAt { get; set; }
        }

        [Table("Employee")]
        public class Employee
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public int? SalMasterId { get; set; }
            public string? EmpCode { get; set; }
            public string? EmpName { get; set; }
            public string? Gender { get; set; }
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? DOB { get; set; }
            public string? Mobile_No { get; set; }
            public string? Email { get; set; }
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? DOJ { get; set; }
            public string? Qualification { get; set; }
            public string? Designation { get; set; }
            public string? PAN { get; set; }
            public string? AadhaarNo { get; set; }
            public bool? PFInd { get; set; }
            public string? PFNo { get; set; }
            public string? UAN { get; set; }
            public bool? ESIInd { get; set; }
            public string? ESINo { get; set; }
            public bool? LeaveInd { get; set; } = false;
            public bool? BonusInd { get; set; } = false;
            public decimal? GrossSalary { get; set; }
            public string? ClientId { get; set; }
            public string? CompanyId { get; set; }
            public int? DeptId { get; set; }
            public string? Dept { get; set; }
            public string? FathersName { get; set; }
            public string? Com_perc_type { get; set; }
            public decimal? Com_perc { get; set; }
            public string? Head { get; set; }
            public string? BloodGroup { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public string? EmployeeType { get; set; }
            public ICollection<EmployeeBank>? EmployeeBanks { get; set; }
            public string? ImagePath { get; set; }
            public string? ResumePath { get; set; }
            public string? AadhaarPath { get; set; }
            public string? PanPath { get; set; }
            public string? HigherQualificationDocPath { get; set; }            
            public string? PoliceVerificationDocPath { get; set; }
            //public string? BankPassbookDocPath { get; set; }            
            public string? PassportDocPath { get; set; }
            public string? PermanentAddress { get; set; }
            public string? LocalAddress { get; set; }
            public bool? IsProfileCompleted { get; set; }
            public bool? IsProfileApproved { get; set; }
            public ICollection<EmployeeDocument>? EmployeeDocuments { get; set; }

            public bool? IsLeaveApplicable { get; set; }
            public bool? IsPLApplicable { get; set; }
            public bool? IsCLApplicable { get; set; }
            public bool? IsFLApplicable { get; set; }
            public bool? IsInsuranceApplicable { get; set; }
            public string? InsuranceNo { get; set; }
            public string? InsuranceDocPath { get; set; }



            public decimal? TotalRemainingLeave { get; set; }
            public decimal? RemainingPaidLeave { get; set; }
            public decimal? RemainingCasualLeave { get; set; }
            public decimal? RemainingFestivalLeave { get; set; }
        }
        [Table("EmployeeOtherDocuments")]
        public class EmployeeDocument
        {
            [Key]
            public int Id { get; set; }
            public string FileName { get; set; }
            public string FilePath { get; set; }
            public int EmployeeId { get; set; }
            public string EmpCode { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            [JsonIgnore]
            public Employee Employee { get; set; }
        }

        [Table("EmployeeBankDetails")]
        public class EmployeeBank
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            [ForeignKey("Employee")]
            public int? EmpId { get; set; }
            public string? EmpCode { get; set; }

            [Required, Display(Name = "AC No*")]
            public string? ACNo { get; set; }

            [Required, Display(Name = "Bank*")]
            public string? Bank { get; set; }

            [Required, Display(Name = "Branch*")]
            public string? Branch { get; set; }

            [Display(Name = "IFSC*")]
            public string? IFSC { get; set; }

            [Required, Display(Name = "Pay Mode*")]
            public string? Pay_mode { get; set; } = "NEFT";
            public string? BankPassbookDocDocPath { get; set; }         
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            [JsonIgnore]
            public Employee? Employee { get; set; }
        }

        [Table("EmployeeAttendanceDaily")]
        public class EmployeeAttendanceDaily
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public DateTime AttendanceDate { get; set; }
            public string AttendanceStatus { get; set; }
            public string AttendanceRemarks { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }
            public string InTime { get; set; }
            public string OutTime { get; set; }
            public string Shift { get; set; }            
            public string Remarks { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public Boolean IsActive { get; set; }
            public string InRemarks { get; set; }
            public string OutRemarks { get; set; }
            public string LeaveType { get; set; }
        }

        [Table("EmployeeAttendance")]
        public class EmployeeAttendance
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string Month { get; set; }
            public int Year { get; set; }
            public decimal TotalDays { get; set; }
            public decimal PrsDays { get; set; }
            public decimal ExtraDays { get; set; }
            public decimal AbsDays { get; set; }
            public decimal OffDays { get; set; }
            public decimal? WorkDays { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }


        [Table("OrderMaster")]
        public class OrderMaster
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

            public int Id { get; set; }
            public string OrderNo { get; set; }
            public string ClientName { get; set; }
            public string CompanyName { get; set; }
            public string CompanyGSTIN { get; set; }
            public DateTime OrderStartDate { get; set; }
            public DateTime OrderEndDate { get; set; }
            public string OrderType { get; set; }
            public decimal OrderValue { get; set; }
            public decimal OrderPrice { get; set; } = 0;
            public decimal OrderTax { get; set; } = 0;
            public decimal OrderTotal { get; set; } = 0;
            public decimal OrderDiscount { get; set; }        
            public string PaymentTerms { get; set; }        
            public string BillingAddress { get; set; }          
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }
            public string Remarks { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
            public bool IsOrderClosed { get; set; }
        }



        [Table("OrderDeptMapping")]
        public class OrderDeptMapping
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public int OrderId { get; set; }           
        }


        [Table("OrderEmpMapping")]
        public class OrderEmpMapping
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
        }



        [Table("EmployeeLeaveTransaction")]
        public class EmployeeLeaveTransaction
        {
            [Key]          
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string LeaveType { get; set; }
            public DateTime LeaveTakenOn { get; set; }            
            public string Remarks { get; set; }         
            public decimal TotalRemainingLeave { get; set; }
            public decimal RemainingPaidLeave { get; set; }
            public decimal RemainingCasualLeave { get; set; }
            public decimal RemainingFestivalLeave { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }                           
            public Boolean IsDeleted { get; set; }
            public Boolean IsActive { get; set; }

        }

        [Table("LeaveTypeMaster")]
        public class LeaveTypeMaster
        {
            [Key]
            public int Id { get; set; }
            public string Name { get; set; }
            public string Code { get; set; }
            public decimal? TotalNoOfLeave { get; set; }           
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }           
        }

        [Table("Department")]
        public class Department
        {
            [Key]
            public int Id { get; set; }
            public string DeptCode { get; set; }
            public string DeptName { get; set; }
            public string Address { get; set; }
            public string Phone { get; set; }
            public string Email { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }



        #endregion


        #region Auth 
        [Table("EmailOtp")]
        public class EmailOtp
        {
            [Key]
            public int Id { get; set; }
            public string Email { get; set; }
            public string OtpCode { get; set; }
            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
            public DateTime ExpiresAt { get; set; }
            public bool IsUsed { get; set; } = false;
        }
        //        CREATE TABLE EmailOtp(
        //            Id INT IDENTITY(1,1) PRIMARY KEY,
        //        Email NVARCHAR(256) NOT NULL,
        //            OtpCode NVARCHAR(10) NOT NULL,
        //            CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        //    ExpiresAt DATETIME2 NOT NULL,
        //    IsUsed BIT NOT NULL DEFAULT 0
        //);

        // Models/Entities/AuditLog.cs
        [Table("AuditLog")]
        public class AuditLog
        {
            [Key]
            public int Id { get; set; }
            public string EntityName { get; set; }
            public string Action { get; set; }
            public string UserId { get; set; }
            public DateTime Timestamp { get; set; } = DateTime.UtcNow;
            public string Details { get; set; }
        }

        #endregion
    }
}
