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
            public string? EmpName { get; set; }
            public string? EmpCode { get; set; }         
            public string? Gender { get; set; }
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? DOB { get; set; }
            public string? Mobile_No { get; set; }
            public string? Email { get; set; }
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? DOJ { get; set; }
            public DateTime? DOE { get; set; }           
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
            public decimal? CTCAmount { get; set; }
            public bool? IsProTaxDeductionApplied { get; set; }
            public string? StateCode { get; set; }


            public bool? IsResigned { get; set; }
            public bool? IsOfferLetterVisible { get; set; }
            public bool? IsExperienceLetterVisible { get; set; }
            public bool? IsReleivingLetterVisible { get; set; }
            public bool? IsNOCLetterVisible { get; set; }
            public bool? IsInsuranceLetterVisible { get; set; }
            public bool? IsGatePassLetterVisible { get; set; }
            public bool? IsMedicalLetterVisible { get; set; }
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

            public DateTime? IssueDate { get; set; }
            public DateTime? ExpiryDate { get; set; }

            public bool? IsActive { get; set; }
            [JsonIgnore]
            public Employee Employee { get; set; }            
            public int? DocumentMasterId { get; set; }            
            public bool? IsVisible { get; set; }
            public string DocumentNo { get; set; }

            public DocumentMaster DocumentMasters { get; set; }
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


        //[Table("OrderMaster")]
        //public class OrderMaster
        //{
        //    [Key]
        //    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

        //    public int Id { get; set; }
        //    public string OrderNo { get; set; }
        //    public string ClientName { get; set; }
        //    public string CompanyName { get; set; }
        //    public string CompanyGSTIN { get; set; }
        //    public DateTime OrderStartDate { get; set; }
        //    public DateTime OrderEndDate { get; set; }
        //    public string OrderType { get; set; }
        //    public decimal OrderValue { get; set; }
        //    public decimal OrderPrice { get; set; } = 0;
        //    public decimal OrderTax { get; set; } = 0;
        //    public decimal OrderTotal { get; set; } = 0;
        //    public decimal OrderDiscount { get; set; }        
        //    public string PaymentTerms { get; set; }        
        //    public string BillingAddress { get; set; }          
        //    public string CreatedBy { get; set; }
        //    public DateTime CreatedDate { get; set; }
        //    public string Remarks { get; set; }
        //    public string UpdatedBy { get; set; }
        //    public DateTime? UpdatedDate { get; set; }
        //    public bool IsActive { get; set; }
        //    public bool IsOrderClosed { get; set; }
        //}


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
            public decimal? TotalRemainingLeave { get; set; }
            public decimal? RemainingPaidLeave { get; set; }
            public decimal? RemainingCasualLeave { get; set; }
            public decimal? RemainingFestivalLeave { get; set; }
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

            public bool? IsStatutoryBasedOnPresentDays { get; set; }
            public int? ClientId { get; set; }            
        }

        [Table("DoWoMaster")]
        public class DoWoMaster
        {
            [Key]
            public int Id { get; set; }
            public int? EmpId { get; set; }
            [Display(Name = "Order Type")]
            public string OrderType { get; set; }
            [Display(Name = "DO/WO Number")]
            public long OrderNo { get; set; }
            [Display(Name = "Item Number")]
            public string OrderItemNo { get; set; }
            [Display(Name = "DO/WO Rate")]
            public decimal? Rate { get; set; }
            [Display(Name = "Valid From")]
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? ValidFrom { get; set; }
            [Display(Name = "Valid Upto")]
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? ValidTo { get; set; }
            public bool IsActive { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
        }


        [Table("EmpDocWizard")]
        public class EmpDocWizard
        {

            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public int EMPID { get; set; }
            public int DOCID { get; set; }
            public string DocName { get; set; }
            public Boolean Uploaded { get; set; }
            public Boolean Validate { get; set; }
            public Boolean IsActive { get; set; }
            public string Remarks { get; set; }

            public DateTime? ValidityTill { get; set; }
            public DateTime UpdatedOn { get; set; }
            public string UpdatedBy { get; set; }
        }


        [Table("EmployeeSalary")]
        public class EmployeeSalary
        {
            [Key]
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string SalMonth { get; set; }
            public int SalYear { get; set; }
            public string SalType { get; set; }
            public decimal Scale_Basic { get; set; }
            public decimal Basic { get; set; }
            public decimal Scale_DA { get; set; }
            public decimal DA { get; set; }
            public decimal Scale_HRA { get; set; }
            public decimal HRA { get; set; }
            public decimal Scale_Conv_Allow { get; set; }
            public decimal Conv_Allow { get; set; }
            public decimal Scale_Weekly_Allow { get; set; }
            public decimal Weekly_Allow { get; set; }
            public decimal Scale_Spl_Allow { get; set; }
            public decimal Spl_Allow { get; set; }
            public decimal Scale_Edu_Allow { get; set; }
            public decimal Edu_Allow { get; set; }
            public decimal Scale_Earning_Bonus { get; set; }
            public decimal Earning_Bonus { get; set; }
            public decimal Scale_Earning_Leave { get; set; }
            public decimal Earning_Leave { get; set; }
            public decimal Scale_Earning_Advance { get; set; }
            public decimal Earning_Advance { get; set; }
            public decimal Scale_Other_Allowance { get; set; }
            public decimal Other_Allowance { get; set; }
            public decimal Scale_PF_Employer { get; set; }
            public decimal PF_Employer { get; set; }
            public decimal Scale_PF_Employee { get; set; }
            public decimal PF_Employee { get; set; }
            public decimal Scale_ESIC_Employer { get; set; }
            public decimal ESIC_Employer { get; set; }
            public decimal Scale_ESIC_Employee { get; set; }
            public decimal ESIC_Employee { get; set; }
            public bool LeaveInd { get; set; }
            public bool BonusInd { get; set; }
            public decimal Scale_TDS { get; set; }
            public decimal TDS { get; set; }
            public decimal Scale_Deduction_Advance { get; set; }
            public decimal Deduction_Advance { get; set; }
            public decimal Scale_Deduction_Bonus { get; set; }
            public decimal Deduction_Bonus { get; set; }
            public decimal Scale_Deduction_Leave { get; set; }
            public decimal Deduction_Leave { get; set; }
            public long? DoNo { get; set; }
            public decimal? DoRate { get; set; }
            public decimal? Perc { get; set; }
            [DisplayFormat(DataFormatString = "{0:0.000}", ApplyFormatInEditMode = true)]
            public decimal Qty { get; set; }
            public decimal Scale_Amt { get; set; }
            public decimal Amt { get; set; }
            public decimal Rate { get; set; }
            [DisplayFormat(DataFormatString = "{0:0.00}", ApplyFormatInEditMode = true)]
            public decimal Scale_Total_Deduction { get; set; }
            public decimal Total_Deduction { get; set; }

            public decimal? ProTax_Deduction { get; set; }     
            public decimal Scale_Total_Allowance { get; set; }
            public decimal Total_Allowance { get; set; }
            [DisplayFormat(DataFormatString = "{0:0.00}", ApplyFormatInEditMode = true)]
            public decimal Scale_Total_Earning { get; set; }
            public decimal Total_Earning { get; set; }
            public decimal GrossAmt { get; set; }
            public int AdjustmentType { get; set; }
            public decimal Adjustment { get; set; }
            public string AdjustmentRemarks { get; set; }
            public decimal PaidAmt { get; set; }
            public decimal PrsDay { get; set; }
            public decimal WorkDays { get; set; }
            [DisplayFormat(DataFormatString = "{0:0.00}", ApplyFormatInEditMode = true)]
            public decimal CTCMonth { get; set; }
            public string BankName { get; set; }
            public string BankBranch { get; set; }
            public string BankACNo { get; set; }
            public string BankIFSC { get; set; }
            public DateTime CreatedDate { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }


        [Table("SalaryAdjustment")]
        public class SalaryAdjustment
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            [Required]
            [StringLength(20, MinimumLength = 3, ErrorMessage = "Invalid Month")]
            public string Month { get; set; }
            [Range(2020, 2030, ErrorMessage = "Invalid Year")]
            public int Year { get; set; }
            public int AdjustType { get; set; }
            public decimal AdjustAmount { get; set; }
            public string Remarks { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }



        [Table("SalaryMaster")]
        public class SalaryMaster
        {
            [Key]
            public int Id { get; set; }
            public string Name { get; set; }
            [Display(Name = "Sal Type")]
            public string SalType { get; set; }
            [Display(Name = "Basic Rate")]
            public decimal Rate { get; set; }
            [Display(Name = "Dearness Allowance")]
            public decimal Dearness_Allowance { get; set; }
            [Display(Name = "H.R.A %")]
            public decimal HRA_Perc { get; set; }
            [Display(Name = "Conveyance Allowance %")]
            public decimal Conveyance_Perc { get; set; }
            [Display(Name = "Educational Allowance %")]
            public decimal Education_Perc { get; set; }
            [Display(Name = "Weekly Allowance")]
            public bool Weekly_Allowance { get; set; }
            [Display(Name = "Special Allowance")]
            public bool Special_Allowance { get; set; }
            [Display(Name = "Earning Bonus %")]
            public decimal Earning_Bonus { get; set; }
            [Display(Name = "Earning Leave %")]
            public decimal Earning_Leave { get; set; }
            [Display(Name = "Earning Advance %")]
            public decimal Earning_Advance { get; set; }
            [Display(Name = "PF % (Employee)")]
            public decimal PF_Perc_Employee { get; set; }
            [Display(Name = "PF % (Employer)")]
            public decimal PF_Perc_Employer { get; set; }
            [Display(Name = "ESI % (Employee)")]
            public decimal ESI_Perc_Employee { get; set; }
            [Display(Name = "ESI % (Employer)")]
            public decimal ESI_Perc_Employer { get; set; }
            [Display(Name = "TDS %")]
            public decimal TDS_Perc { get; set; }
            [Display(Name = "Deduction Advance %")]
            public decimal Deduction_Advance { get; set; }
            [Display(Name = "Deduction Bonus %")]
            public decimal Deduction_Bonus { get; set; }
            [Display(Name = "Deduction Leave %")]
            public decimal Deduction_Leave { get; set; }
            public bool? IsActive { get; set; }

            public string CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public decimal? Basic { get; set; }
            public ICollection<SalaryMasterTransaction> SalaryTransactions { get; set; }
        }

        [Table("SalaryMasterTransaction")]
        public class SalaryMasterTransaction
        {
            [Key]
            public int Id { get; set; }

            [ForeignKey("SalaryMaster")]
            public int SalaryMasterId { get; set; }
            public SalaryMaster SalaryMaster { get; set; }

            // The period for which this record is valid
            [Display(Name = "Effective From")]
            public DateTime EffectiveFrom { get; set; }

            [Display(Name = "Effective To")]
            public DateTime? EffectiveTo { get; set; }

            // Copy all salary-related fields from SalaryMaster
            public string Name { get; set; }
            public string SalType { get; set; }
            public decimal Rate { get; set; }
            public decimal? Basic { get; set; }
            public decimal Dearness_Allowance { get; set; }
            public decimal HRA_Perc { get; set; }
            public decimal Conveyance_Perc { get; set; }
            public decimal Education_Perc { get; set; }
            public bool Weekly_Allowance { get; set; }
            public bool Special_Allowance { get; set; }
            public decimal Earning_Bonus { get; set; }
            public decimal Earning_Leave { get; set; }
            public decimal Earning_Advance { get; set; }
            public decimal PF_Perc_Employee { get; set; }
            public decimal PF_Perc_Employer { get; set; }
            public decimal ESI_Perc_Employee { get; set; }
            public decimal ESI_Perc_Employer { get; set; }
            public decimal TDS_Perc { get; set; }
            public decimal Deduction_Advance { get; set; }
            public decimal Deduction_Bonus { get; set; }
            public decimal Deduction_Leave { get; set; }

            // Optional: who/when updated
            public DateTime CreatedOn { get; set; } = DateTime.Now;
            public string UpdatedBy { get; set; }
            public bool IsActive { get; set; }            
        }


        [Table("SalarySpecialAllowance")]
        public class SalarySpecialAllowance
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            [Required]
            [StringLength(20, MinimumLength = 3, ErrorMessage = "Invalid Month")]
            public string Month { get; set; }
            [Range(2020, 2030, ErrorMessage = "Invalid Year")]
            public int Year { get; set; }
            public decimal Amount { get; set; }
            public string Remarks { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }



        //[Table("WO_ProjectTypes")]
        //public class ProjectType
        //{
        //    [Key]
        //    public int Id { get; set; }
        //    public string Name { get; set; }
        //    public string Description { get; set; }
        //}

        //[Table("WO_Projects")]
        //public class Project
        //{
        //    [Key]
        //    public int Id { get; set; }
        //    [ForeignKey("ProjectType")]
        //    public int ProjectTypeId { get; set; }
        //    public string Name { get; set; }
        //    public string Description { get; set; }
        //    public string ImageUrl { get; set; }
        //    public DateTime StartDate { get; set; }
        //    public DateTime EndDate { get; set; }
        //    public string Permission { get; set; }
        //    public ProjectType ProjectType { get; set; }
        //}

        //[Table("WO_ProjectUsers")]
        //public class ProjectUser
        //{
        //    [Key]
        //    public int Id { get; set; }
        //    [ForeignKey("Project")]
        //    public int ProjectId { get; set; }
        //    public string UserId { get; set; }
        //    public string UserType { get; set; }
        //    public Project Project { get; set; }
        //}


        [Table("Client")]
        public partial class Client
        {
            [Key]
            public string ClientId { get; set; }
            public string ClientName { get; set; }
            public string Address { get; set; }
            public string Phone { get; set; }
            public string EMail { get; set; }
            public string Website { get; set; }
        }

        [Table("Company")]
        public partial class Company
        {
            [Key]
            public string CompanyId { get; set; }
            public string CompanyName { get; set; }
            public string Address { get; set; }
            public string ContactNo { get; set; }
            public string Email { get; set; }
            public string Website { get; set; }
            public string VendorCode { get; set; }
            public string PAN { get; set; }
            public string ServiceTaxNo { get; set; }
            public string BankName { get; set; }
            public string BankAccountNo { get; set; }
            public string BankBranch { get; set; }
            public string BankIFSC { get; set; }
        }

        [Table("DocumentMaster")]
        public class DocumentMaster
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int Id { get; set; }
            public string DocDesc { get; set; }
            public Boolean IsActive { get; set; }
            public string Remarks { get; set; }
            public string DocumentName { get; set; }
            public string DocumentCategory { get; set; }
            public string ApplicableTo { get; set; }
            public bool? HasExpiry { get; set; }            
            public string ValidityType { get; set; }  
            public decimal? ValidityPeriod { get; set; }
            public decimal? GracePeriodDays { get; set; }
            public decimal? ReminderBeforeDays { get; set; }      
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? ReminderMailSentDate { get; set; }
            public DateTime? ExpiredMailSentDate { get; set; }
            public bool? IsReminderMailSent { get; set; }
            public bool? IsExpiredMailSent { get; set; }
        }

        [Table("EmployeeWODMaster")]
        public class EmployeeWODMaster
        {
            [Key]
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public int WODNo { get; set; }
            public string WODName { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
            [ForeignKey("EmpId")]
            public Employee? Employee { get; set; }
        }


        [Table("Order")]
        public class Order
        {
            public int Id { get; set; }
            public string OrderNo { get; set; }
            //public string OrderCode { get; set; }
            public string OrderType { get; set; }
            public int DeptId { get; set; }
            public int VendorId { get; set; }
            public int CompanyId { get; set; }
            public int ClientId { get; set; }
            public int? TenantId { get; set; }
            public decimal? OrderValue { get; set; }            
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
            public ICollection<OrderItem> OrderItems { get; set; }
            public string ContactPerson { get; set; }
            public string SACCode { get; set; }
            public string Location { get; set; }
            public string Description { get; set; }
            public int? OrderTypeId { get; set; }

        }

        [Table("OrderItem")]
        public class OrderItem
        {
            public int Id { get; set; }
            public int OrderId { get; set; }      
            public string ItemNo { get; set; }
            public string ItemCode { get; set; }       
            public string Description { get; set; }
            public decimal? Rate { get; set; }
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }       
            public decimal? Quantity { get; set; }
            public decimal? Amount { get; set; }
            public string UOM { get; set; }            
            public int? ItemTypeId { get; set; }
        }


        [Table("CompanyMaster")]
        public class CompanyMaster
        {
            public int Id { get; set; }
            public int? TenantId { get; set; }
            public string Name { get; set; }      
            public string Description { get; set; }
            public string Address { get; set; }
            public string Location { get; set; }
            public string ContactNo { get; set; }
            public string GSTINNo { get; set; }
            public int PaymentTermId { get; set; }
            public string Email { get; set; }
            public string Website { get; set; }           
            public string PAN { get; set; }
            public string ServiceTaxNo { get; set; }
            public string BankName { get; set; }
            public string BankAccountNo { get; set; }
            public string BankBranch { get; set; }
            public string BankIFSC { get; set; }
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }

        [Table("ClientMaster")]
        public class ClientMaster
        {
            public int Id { get; set; }
            public int? TenantId { get; set; }
            public string Name { get; set; }
            public string Code { get; set; }
            public string Description { get; set; }
            public string Address { get; set; }
            public string Location { get; set; }
            public string ContactNo { get; set; }
            public string GSTINNo { get; set; }
            public int PaymentTermId { get; set; }
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }


        [Table("PaymentTermMaster")]
        public class PaymentTermMaster
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Type { get; set; }
            public string Description { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }

        [Table("Project")]
        public class Project
        {
            [Key]
            public int Id { get; set; }
            public int? TenantId { get; set; }
            public string Name { get; set; }    
            public string Description { get; set; }
            public string ImageUrl { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string Duration { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }


        [Table("ClientDeptMapping")]
        public class ClientDeptMapping
        {
            [Key]
            public int Id { get; set; }
            public int ClientId { get; set; }
            public int DeptId { get; set; }

            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }

        [Table("DeptProjectMapping")]
        public class DeptProjectMapping
        {
            [Key]
            public int Id { get; set; }
            public int ProjectId { get; set; }
            public int DeptId { get; set; }

            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }

        [Table("ProjectOrderMapping")]
        public class ProjectOrderMapping
        {
            [Key]
            public int Id { get; set; }
            public int ProjectId { get; set; }
            public string OrderId { get; set; }

            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }


        [Table("ProjectEmpMapping")]
        public class ProjectEmpMapping
        {
            [Key]
            public int Id { get; set; }
            public int EmpId { get; set; }           
            public int ProjectId { get; set; }

            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }

        [Table("OrderEmpMapping")]
        public class OrderEmpMapping
        {
            [Key]
            public int Id { get; set; }
            public int OrderId { get; set; }
            public int EmpId { get; set; }

            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }



        [Table("OrderItemEmpMapping")]
        public class OrderItemEmpMapping
        {
            [Key]
            public int Id { get; set; }
            public int OrderId { get; set; }
            public int OrderItemId { get; set; }
            public int EmpId { get; set; }

            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }
        #endregion

        #region profession tax

        [Table("ProfessionalTaxMaster")]
        public class ProfessionalTaxMaster
        {
            [Key]
            public int Id { get; set; }
            public string PTNumber { get; set; }
            public string StateName { get; set; }        
            public string StateCode { get; set; }
            public DateTime? EffectiveFrom { get; set; }
            public DateTime? EffectiveTo { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public ICollection<ProfessionalTaxSlabMaster> Slabs { get; set; }
        }


        [Table("ProfessionalTaxSlabMaster")]
        public class ProfessionalTaxSlabMaster
        {
            [Key]
            public int Id { get; set; }
            public int ProfessionalTaxMasterId { get; set; }
            public decimal GrossSalaryFrom { get; set; }
            public decimal GrossSalaryTo { get; set; }
            public decimal YearlyTaxAmount { get; set; }
            public decimal? MonthlyTaxAmount { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
         
        }


        #endregion

        [Table("TenantMaster")]
        public class TenantMaster
        {
            [Key]
            public int Id { get; set; }
            public string TenanatCode { get; set; }
            public string Name { get; set; }
            public string Address { get; set; }
            public string ContactNo { get; set; }
            public DateTime? SubscriptionStartFrom { get; set; }
            public DateTime? SubscriptionEndsTo { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }      
        }


        #region Order Billing 


        [Table("OrderBilling")]
        public class OrderBilling
        {
            [Key]
            public int Id { get; set; }       
            public string BillNo { get; set; }
            public int CompanyId { get; set; }
            public int ClientId { get; set; }
            public int DeptId { get; set; }
            public int OrderId { get; set; }
            public DateTime? BillDate { get; set; }
            public DateTime BillDateFrom { get; set; }
            public DateTime? BillDateTo { get; set; }
            public decimal BillAmount { get; set; }
            public decimal GstAmount { get; set; }
            public int? StatusCode { get; set; }
            public decimal TotalBillingAmount { get; set; }
            public string Remarks { get; set; }      
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public ICollection<OrderBillingItem> OrderBillingItems { get; set; }
            public ICollection<OrderBillingTransaction> OrderBillingTransactions { get; set; }
            public decimal? CGSTAmount { get; set; }
            public decimal? SGSTAmount { get; set; }
            public decimal? CGSTPerc { get; set; }
            public decimal? SGSTPerc { get; set; }
            public decimal? IGSTAmount { get; set; }
            public decimal? IGSTPerc { get; set; }
            public DateTime? PaymentReceivedDate { get; set; }
            public decimal? PaymentAmount { get; set; }
            public string? PaymentRemarks { get; set; }

        }



        [Table("OrderBillingItem")]
        public class OrderBillingItem
        {
            [Key]
            public int Id { get; set; }          
            public int OrderBillingId { get; set; }
            public int OrderItemId { get; set; }
            public string ItemNo { get; set; }
            public string Description { get; set; }         
            public decimal Rate { get; set; }
            public decimal Amount { get; set; }
            public string UOM { get; set; }         
            public string Remarks { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public decimal? Quantity { get; set; }
        }


        [Table("OrderBillingStatus")]
        public class OrderBillingStatus
        {
            [Key]
            public int Id { get; set; }        
            public string Name { get; set; }
            public string Description { get; set; }
            public decimal Rate { get; set; }
            public decimal Amount { get; set; }
            public string UOM { get; set; }
            public int CurrentStatusCode { get; set; }
            public int NextStatusCode { get; set; }
            public int PreviousStatusCode { get; set; }                
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }


        [Table("OrderBillingTransaction")]
        public class OrderBillingTransaction
        {
            [Key]
            public int Id { get; set; }
            public int OrderBillingId { get; set; }
            public int StatusCode { get; set; }  
            public string Remarks { get; set; }  
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }

        [Table("ItemTypeMaster")]
        public class ItemTypeMaster
        {
            [Key]
            public int Id { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string Code { get; set; }  
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }

        [Table("OrderTypeMaster")]
        public class OrderTypeMaster
        {
            [Key]
            public int Id { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public string Code { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }

        #endregion

        #region payment Advice


        [Table("OrderBillingPaymentAdvice")]
        public class OrderBillingPaymentAdvice
        {
            [Key]
            public int Id { get; set; }
            public string PaymentDocNo { get; set; }
            public string BankRefNo { get; set; }
            public string PaymentReceivedACNo { get; set; }
            public string PaymentUTRNo { get; set; }
            public decimal? PaymentAmount { get; set; }
            public string PaymentCurrency { get; set; }
            public string PaymentAdviceDocPath { get; set; }
            public decimal? TDSAmount { get; set; }
            public decimal? OtherDeductionAmount { get; set; }
            public decimal? NetBillPaymentAmount { get; set; }   
            public DateTime? PaymentReceivedDate { get; set; }
            public DateTime? PaymentDate { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
            public decimal? PaymentReceivedAmount { get; set; }

            public string Remarks { get; set; }
            public ICollection<OrderBillingPayAdviceItem> AdviceItems { get; set; }
        }


        [Table("OrderBillingPayAdviceItem")]
        public class OrderBillingPayAdviceItem
        {
            [Key]
            public int Id { get; set; }
            public int OrderBillingPayAdviceId { get; set; }
            public int OrderBillingId { get; set; }
            public decimal? PaymentAmount { get; set; }
            public decimal? TDSAmount { get; set; }
            public decimal? OtherDeductionAmount { get; set; }
            public decimal? NetBillPaymentAmount { get; set; }      
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public string Remarks { get; set; }
            [ForeignKey(nameof(OrderBillingPayAdviceId))]
            public OrderBillingPaymentAdvice PaymentAdvice { get; set; }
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

        #region Document Template
        [Table("DocumentTemplateMaster")]
        public class DocumentTemplateMaster
        {
            [Key]
            public int Id { get; set; }      
            public string Name { get; set; }
            public string DocumentContent { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }

        #endregion
    }
}
