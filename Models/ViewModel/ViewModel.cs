using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net.Mail;
using static LHS_WEB_API.Models.TableModel.TableModel;

namespace LHS_WEB_API.Models.ViewModel
{
    public class ViewModel
    {
        #region lhs web office        
        public class EmailSettings
        {
            public string Email { get; set; }
            public string Password { get; set; }
            public string Host { get; set; }
            public string DisplayName { get; set; }
            public int Port { get; set; }
        }
        public class Mailrequest
        {
            public string Email { get; set; }
            public string Subject { get; set; }
            public string Emailbody { get; set; }

            public List<(string FileName, byte[] FileBytes)> Attachments { get; set; } = new();
        }
        public class MailRequestScheduler
        {
            public List<string> To { get; set; } = new();
            public List<string>? Cc { get; set; }
            public List<string>? Bcc { get; set; }

            public string Subject { get; set; }
            public string Emailbody { get; set; }

            // (FileName, FileBytes)
            public List<(string FileName, byte[] FileBytes)>? Attachments { get; set; }
        }

        public class Shift
        {
            public string Name { get; set; }
            public string ShowName { get; set; }
            public TimeSpan Start { get; set; }
            public TimeSpan End { get; set; }
        }

        // You can define this statically or load from DB
        public static List<Shift> Shifts = new List<Shift>
        {
            new() { Name = "Shift-A", ShowName = "Shift-A (6 am - 2 pm)", Start = TimeSpan.Parse("06:00"), End = TimeSpan.Parse("14:00") },
            new() { Name = "Shift-B", ShowName = "Shift-B (2 pm - 10 pm)", Start = TimeSpan.Parse("14:00"), End = TimeSpan.Parse("22:00") },
            new() { Name = "Shift-C", ShowName = "Shift-C (10 pm - 6 am)", Start = TimeSpan.Parse("22:00"), End = TimeSpan.Parse("06:00") }, // overnight
            new() { Name = "Shift-G", ShowName = "Shift-G (9 am - 6 pm)", Start = TimeSpan.Parse("09:00"), End = TimeSpan.Parse("18:00") },
            new() { Name = "Other-1", ShowName = "Other-1 (12 pm - 8 pm)", Start = TimeSpan.Parse("12:00"), End = TimeSpan.Parse("20:00") },
            new() { Name = "Other-2", ShowName = "Other-2 (1 pm - 9 pm)", Start = TimeSpan.Parse("13:00"), End = TimeSpan.Parse("21:00") }
        };


        public class CandidateRegisterDto
        {
            [Required]
            public string FullName { get; set; }

            [Required, EmailAddress]
            public string Email { get; set; }

            [Required]
            public string Mobile { get; set; }
        }
        public class CandidateLoginDto
        {
            [Required, EmailAddress]
            public string Email { get; set; }

            [Required]
            public string OTP { get; set; }
        }


        public class CandidateModel
        {
            public string Username { get; set; }
            public string Name { get; set; }
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public bool? Isactive { get; set; }
            public string? Statusname { get; set; }
            public string Role { get; set; }
        }

        public class UserRegister
        {
            public string UserName { get; set; }
            public string Name { get; set; }
            public string Email { get; set; }
            public string Phone { get; set; }
            public string Password { get; set; }
        }

        public class Confirmpassword
        {
            public int userid { get; set; }
            public string username { get; set; }
            public string otptext { get; set; }
        }

        public class Resetpassword
        {
            public string username { get; set; }
            public string oldpassword { get; set; }
            public string newpassword { get; set; }
        }

        public class Updatepassword
        {
            public string username { get; set; }
            public string password { get; set; }
            public string otptext { get; set; }
        }

        public class Updatestatus
        {
            public string username { get; set; }
            public bool status { get; set; }
        }

        public class UpdateRole
        {
            public string username { get; set; }
            public string role { get; set; }
        }

        public class APIResponse
        {
            public int ResponseCode { get; set; }
            public string Result { get; set; }
            public string Message { get; set; }
        }
        public class ApiResult
        {
            public bool IsSuccessful { get; set; }
            public string Message { get; set; }
        }

        public class ApiResult<T>
        {
            public T Data { get; set; }
            public bool IsSuccessful { get; set; }
            public string Message { get; set; }
        }
        public class PagedResult<T>
        {
            public List<T> Items { get; set; } = new();
            public int PageNumber { get; set; }
            public int PageSize { get; set; }
            public int TotalRecords { get; set; }
        }

        public class UserCred
        {
            public string username { get; set; }
            public string password { get; set; }
        }
        public class TokenResponse
        {
            public string Token { get; set; }
            public string RefreshToken { get; set; }
            public string UserRole { get; set; }
        }

        public class JwtSettings
        {
            public string securitykey { get; set; }
        }

        public class Appmenu
        {
            public string code { get; set; }
            public string Name { get; set; }
        }
        public class EmployeeCodeListRequest
        {
            public int? DeptId { get; set; }
            public string Month { get; set; }
            public int? Year { get; set; }
        }

        public class MonthlyAttendanceRequest
        {
            public int? DeptId { get; set; }
            public string Month { get; set; }
            public int Year { get; set; }
        }

        public class Menupermission
        {
            public string code { get; set; }
            public string Name { get; set; }
            public bool Haveview { get; set; }
            public bool Haveadd { get; set; }
            public bool Haveedit { get; set; }
            public bool Havedelete { get; set; }
        }

        public class EmployeeViewModel
        {
            public int Id { get; set; }
            [Display(Name = "Salary Type*")]
            public int? SalMasterId { get; set; }
            [Display(Name = "Salary Type*")]
            public string SalMasterName { get; set; }
            [Display(Name = "Salary Type*")]
            public string SalMasterType { get; set; }
            [Display(Name = "Emp Code")]
            public string EmpCode { get; set; }
            [Required, Display(Name = "Name*")]
            public string EmpName { get; set; }
            [Display(Name = "Gender*")]
            public string Gender { get; set; }
            [Display(Name = "DOB*")]
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? DOB { get; set; }
            [Display(Name = "Mobile No")]
            public string Mobile_No { get; set; }
            public string Email { get; set; }
            [Display(Name = "DOJ*")]
            [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
            public DateTime? DOJ { get; set; }
            [Display(Name = "Qualification")]
            public string Qualification { get; set; }
            [Display(Name = "Designation")]
            public string Designation { get; set; }
            [Display(Name = "Pan No")]
            public string PAN { get; set; }
            [Display(Name = "Aadhaar No")]
            public string AadhaarNo { get; set; }
            [Display(Name = "PF Applicable*")]
            public bool PFInd { get; set; }
            [Display(Name = "PF No")]
            public string PFNo { get; set; }
            [Display(Name = "UAN")]
            public string UAN { get; set; }
            [Display(Name = "ESI No")]
            public string ESINo { get; set; }
            [Display(Name = "ESI Applicable*")]
            public bool ESIInd { get; set; }
            [Display(Name = "Leave Applicable*")]
            public bool LeaveInd { get; set; }
            [Display(Name = "Bonus Applicable*")]
            public bool BonusInd { get; set; }
            [Display(Name = "Gross Salary")]
            public decimal? GrossSalary { get; set; }
            [Display(Name = "Client*")]
            public string ClientId { get; set; }
            [Display(Name = "Client*")]
            public string ClientName { get; set; }
            [Display(Name = "Company*")]
            public string CompanyId { get; set; }
            public int? DepartmentId { get; set; }
            [Display(Name = "Department")]
            public string DepartmentName { get; set; }
            [Display(Name = "Fathers Name*")]
            public string FathersName { get; set; }
            [Display(Name = "Company % Type*")]
            public string Com_perc_type { get; set; }
            [Display(Name = "Company %*")]
            public decimal Com_perc { get; set; }
            [Display(Name = "Head")]
            public string Head { get; set; }
            [Display(Name = "Blood Group")]
            public string BloodGroup { get; set; }
            public bool IsActive { get; set; }
            public string EmployeeType { get; set; }
            public EmployeeBank EmployeeBank { get; set; }
            public List<EmpDocWizardViewModel> EmpDocWizardViewModel { get; set; }
        }

        public class EmpDocWizardViewModel
        {
            public int Id { get; set; }
            public int EMPID { get; set; }
            public int DOCID { get; set; }
            public string DocName { get; set; }
            public string DocDesc { get; set; }
            public Boolean Uploaded { get; set; }
            public Boolean Validate { get; set; }
            public DateTime? ValidityTill { get; set; }
            public Boolean IsActive { get; set; }
            public string Remarks { get; set; }
            public DateTime UpdatedOn { get; set; }
            public string UpdatedBy { get; set; }
        }


        public class ExistingEmployeeDTO
        {
            public int Id { get; set; }
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public string Email { get; set; }

        }

        public class EmployeeDTO
        {
            public int? Id { get; set; }
            public int? SalMasterId { get; set; }
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public string? Gender { get; set; }
            public string? DOB { get; set; }
            public string? Mobile_No { get; set; }
            public string Email { get; set; }
            public string? DOJ { get; set; }
            public string? Qualification { get; set; }
            public string? Designation { get; set; }
            public string? PANNo { get; set; }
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
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public string? EmployeeType { get; set; }
            public string? EmployeeBanksJson { get; set; }
            public List<EmployeeBankDTO>? EmployeeBanks { get; set; }
            public string? PermanentAddress { get; set; }
            public string? LocalAddress { get; set; }
            // File attachments from Form
            public IFormFile? Image { get; set; }
            public IFormFile? Resume { get; set; }
            public IFormFile? Aadhaar { get; set; }
            public IFormFile? Pan { get; set; }
            public IFormFile? HigherQualificationDoc { get; set; }
            public IFormFile? PoliceVerification { get; set; }
            public IFormFile? Passport { get; set; }
            public IFormFile? BankPassbookDoc { get; set; }
            public List<IFormFile>? OtherDocs { get; set; }
            public string? ImagePath { get; set; }
            public string? ResumePath { get; set; }
            public string? AadhaarPath { get; set; }
            public string? PanPath { get; set; }
            public string? HigherQualificationDocPath { get; set; }
            public string? BankPassbookDocPath { get; set; }
            public List<string>? OtherDocPaths { get; set; }
            public string? PoliceVerificationPath { get; set; }
            public string? PassportPath { get; set; }
            public bool? IsProfileCompleted { get; set; }
            public bool? IsProfileApproved { get; set; }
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
            public List<EmployeeAuthDocDTO>? EmployeeAuthDocs { get; set; }
        }

        public class EmployeeAuthDocDTO
        {
            public string? DocPath { get; set; }
            public string? Name { get; set; }      
        }

        public class EmployeeBankDTO
        {
            public string? AccountNumber { get; set; }
            public string? BankName { get; set; }
            public string? IFSC { get; set; }
            public string? Branch { get; set; }
            public bool? IsPrimary { get; set; }
            public bool? IsActive { get; set; }
        }

        public class EmployeeUpdateDTO
        {
            public int? Id { get; set; }
            public int? SalMasterId { get; set; }
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public string? Gender { get; set; }
            public string? DOB { get; set; }
            public string? Mobile_No { get; set; }
            public string Email { get; set; }
            public string? DOJ { get; set; }
            public string? Qualification { get; set; }
            public string? Designation { get; set; }
            public string? PANNo { get; set; }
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
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public string? EmployeeType { get; set; }
            public string? EmployeeBanksJson { get; set; }
            public List<EmployeeBankDTO>? EmployeeBanks { get; set; }
            public string? PermanentAddress { get; set; }
            public string? LocalAddress { get; set; }
            public bool? IsLeaveApplicable { get; set; }
            public bool? IsPLApplicable { get; set; }
            public bool? IsCLApplicable { get; set; }
            public bool? IsFLApplicable { get; set; }
            public bool? IsInsuranceApplicable { get; set; }
            public string? InsuranceNo { get; set; }
            public string? InsuranceDocPath { get; set; }


            public bool? IsProTaxDeductionApplied { get; set; }
            public string? StateCode { get; set; }
            public decimal? CTCAmount { get; set; }
        }
        public class EmployeeAttendanceDailyModel
        {
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string Month { get; set; }
            public int Year { get; set; }
            public DateTime AttendanceDate { get; set; }
            public string InTime { get; set; }
            public string OutTime { get; set; }
            public string Remarks { get; set; }
            public string AttendanceStatus { get; set; }
            public string AttendanceRemarks { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public Boolean IsActive { get; set; }
        }

        public class AttendanceDailyModel
        {
            public string AttendanceDate { get; set; }
            public string? InTime { get; set; }
            public string? OutTime { get; set; }
            public string AttendanceRemarks { get; set; }
            public string Status { get; set; }
            public string Shift { get; set; }
            public string InRemarks { get; set; }
            public string OutRemarks { get; set; }
            public string LeaveType { get; set; }

            public string LeaveTypeSign { get; set; }

        }

        public class EmployeeAttendanceDTO
        {
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public string Department { get; set; }
            public string Month { get; set; }
            public int Year { get; set; }
            public decimal? TotalDays { get; set; }
            public decimal? PrsDays { get; set; }
            public decimal? LeaveDays { get; set; }
            public decimal? ExtraDays { get; set; }
            public decimal? AbsDays { get; set; }
            public decimal? OffDays { get; set; }
            public decimal? WorkDays { get; set; }
            public bool IsChecked { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; }
            public string UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
        }



        public class EmployeeProcessedSalaryDTO
        {
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string SalMonth { get; set; }
            public int SalYear { get; set; }

        }

        public class EmployeeQueryParameters
        {
            public int Page { get; set; } = 0;
            public int PageSize { get; set; } = 10;
            public string? SortField { get; set; }
            public string? SortDirection { get; set; } = "asc";
            public Dictionary<string, string>? Filters { get; set; } = new();
        }


        public class EmployeeApproveProfileDTO
        {
            public int Id { get; set; }
            public int EmpId { get; set; }
            public string EmpCode { get; set; }

            public bool? IsActive { get; set; }
            public bool? IsProfileCompleted { get; set; }
            public bool? IsProfileApproved { get; set; }

            public bool? IsLeaveApplicable { get; set; }
            public bool? IsPLApplicable { get; set; }
            public bool? IsCLApplicable { get; set; }
            public bool? IsFLApplicable { get; set; }

            public decimal? TotalRemainingLeave { get; set; }
            public decimal? RemainingPaidLeave { get; set; }
            public decimal? RemainingCasualLeave { get; set; }
            public decimal? RemainingFestivalLeave { get; set; }          
            public decimal? TotalRemainingCount { get; set; }
            public decimal? TakenCount { get; set; }
            public List<EmployeeWODS> WODS { get; set; }



            public bool? IsOfferLetterVisible { get; set; }

        }

        public class EmployeeWODS
        {
            public int? EmpId { get; set; }
            public string? EmpCode { get; set; }
            public int WODNo { get; set; }
            public string WODName { get; set; }
        }

        public class EmpUploadAttchmentDTO
        {
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string UserName { get; set; }
            public IFormFile? Image { get; set; }
            public IFormFile? Resume { get; set; }
            public IFormFile? Aadhaar { get; set; }
            public IFormFile? Pan { get; set; }
            public IFormFile? HigherQualificationDoc { get; set; }
            public List<IFormFile>? OtherDocs { get; set; }
            public IFormFile? Passport { get; set; }
            public IFormFile? PoliceVerification { get; set; }
            public IFormFile? BankPassbookDoc { get; set; }
            public List<OtherDocsDTO>? RenewalDocs { get; set; }

        }

        public class EmpDocumentUploadAttchmentDTO
        {
            public int EmpId { get; set; }
            public string EmpCode { get; set; }                          
            public List<OtherDocsDTO>? OtherDocs { get; set; }
        }

        public class EmpProfileImagesDTO
        {
            public int EmpId { get; set; }
            public string EmpCode { get; set; }     
            public List<IFormFile>? ProfileImages { get; set; }   
        }

        public class OtherDocsDTO
        {
            public string DocumentNo { get; set; }   
            public int DocumentMasterId { get; set; }
            public IFormFile? Docs { get; set; }
            public DateTime? IssueDate { get; set; }
            public DateTime? ValidityTill { get; set; }
        }


        public class JobApplicationDto
        {
            public string FullName { get; set; }
            public string Phone { get; set; }
            public string Email { get; set; }
            public string Address { get; set; }
            public string Position { get; set; }
            public string CoverLetter { get; set; }

            public IFormFile CvFile { get; set; }
        }


        public class EmployeeLeaveDTO
        {
            public int? Id { get; set; }
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public bool? IsProfileCompleted { get; set; }
            public bool? IsProfileApproved { get; set; }

            public bool? IsLeaveApplicable { get; set; }
            public bool? IsPLApplicable { get; set; }
            public bool? IsCLApplicable { get; set; }
            public bool? IsFLApplicable { get; set; }

            public decimal? TotalRemainingLeave { get; set; }
            public decimal? RemainingPaidLeave { get; set; }
            public decimal? RemainingCasualLeave { get; set; }
            public decimal? RemainingFestivalLeave { get; set; }

            public decimal? EligiblePaidLeave { get; set; }
            public decimal? EligibleCasualLeave { get; set; }
            public decimal? EligiblegFestivalLeave { get; set; }
            public decimal? RemainingCount { get; set; }
            public decimal? TakenCount { get; set; }
            public decimal? EligibleCount { get; set; }
            public string Text { get; set; }
            public string Value { get; set; }
        }

        public class CustomSelectListItem : SelectListItem
        {
            public string CustomText { get; set; }
        }

        public class DepartmentDTO
        {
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


        public partial class SalaryInfo
        {
            public Employee Employee { get; set; }
            public EmployeeSalary EmpSalary { get; set; }
            public decimal PF_Perc_Employee { get; set; }
            public decimal PF_Perc_Employer { get; set; }
            public decimal ESI_Perc_Employee { get; set; }
            public decimal ESI_Perc_Employer { get; set; }
            public bool Checked { get; set; }

            public SalaryInfo()
            {
                Checked = false;
            }
        }
        public class SalarySlip
        {
            public string SalMonth { get; set; }
            public int SalYear { get; set; }
            public Employee Employee { get; set; }
            public EmployeeSalary EmployeeSalary { get; set; }
            public Department Department { get; set; }
            public decimal DeductionPFScale { get; set; }
            public decimal DeductionPF { get; set; }
            public decimal DeductionESICScale { get; set; }
            public decimal DeductionESIC { get; set; }

        }

        public class FormVii
        {
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public int? DeptId { get; set; }
            public string Designation { get; set; }
            public string SubDes { get; set; }
            public string SalType { get; set; }
            public string SalMonth { get; set; }
            public int SalYear { get; set; }
            public decimal Rate { get; set; }
            public decimal DA { get; set; }
            public decimal Weekly_Allow { get; set; }
            public decimal Adjustment { get; set; }
            public int AdjustmentType { get; set; }
            public decimal PrsDay { get; set; }
            //public decimal? DallyRatePiceeRate { get; set; }

            //public decimal? BasicWages { get; set; }
            //public decimal? DearnessAllowance { get; set; }
            //public decimal? Total { get; set; }
            //public decimal? ESIPer { get; set; }

            //public decimal? PFPer { get; set; }

            //public decimal? Other { get; set; }
            //public decimal? NetAmountPaid  { get; set; }





        }
        public class FormViiModel
        {
            public List<FormVii> formViis { get; set; }
        }


        public class SalaryExportForBank
        {
            public string SNo { get; set; }
            public string CompAcNo { get; set; }
            public decimal Amount { get; set; }
            public string EmpAcNo { get; set; }
            public string EmpAccountType { get; set; }
            public string EmpBankName { get; set; }
            public string EmpBankBranch { get; set; }
            public string EmpIFSC { get; set; }
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public string EmpDeptCode { get; set; }
            public string EmpDeptName { get; set; }
        }

        public class CustomAttachment : Attachment
        {
            private byte[] _fileBytes { get; set; }
            private Stream _contentStream { get; set; }
            private string _name { get; set; }
            private string _mediaType { get; set; }
            public CustomAttachment(string fileName) : base(fileName) { }
            public CustomAttachment(string fileName, string mediaType) : base(fileName, mediaType) { }
            public CustomAttachment(string fileName, System.Net.Mime.ContentType contentType) : base(fileName, contentType) { }
            public CustomAttachment(Stream contentStream, string name) : base(contentStream, name) { }
            public CustomAttachment(Stream contentStream, System.Net.Mime.ContentType contentType) : base(contentStream, contentType) { }
            public CustomAttachment(Stream contentStream, string name, string mediaType) : base(contentStream, name, mediaType) { }
            public CustomAttachment(byte[] _fileBytes, string name, string mediaType) : base(new MemoryStream(_fileBytes), name, mediaType) { }
        }

        public class EmployeeAttendancePDFDTO
        {
            public string EmpName { get; set; }
            public string EmpCode { get; set; }
            public string Department { get; set; }
            public string Month { get; set; }
            public int Year { get; set; }
            public List<AttendanceDayDTO> AttendanceDays { get; set; } = new List<AttendanceDayDTO>();
            public decimal TotalPresent { get; set; }
            public decimal TotalAbsent { get; set; }
            public decimal TotalLeave { get; set; }
            public decimal TotalWorkingDays { get; set; }
            public decimal TotalOff { get; set; }

        }

        public class AttendanceDayDTO
        {
            public DateTime AttendanceDate { get; set; }
            public int Day { get; set; }
            public string Status { get; set; }
            public string Shift { get; set; }
            public string InTime { get; set; }
            public string OutTime { get; set; }
            public string Remarks { get; set; }
        }





        public class BankSalaryProcessedPDFDTO
        {
            //public string EmpName { get; set; }
            //public string EmpCode { get; set; }
            public string Department { get; set; }
            public string Month { get; set; }
            public int Year { get; set; }
            public List<AttendanceDayDTO> AttendanceDays { get; set; } = new List<AttendanceDayDTO>();
            public decimal TotalPresent { get; set; }
            public decimal TotalAbsent { get; set; }
            public decimal TotalLeave { get; set; }
            public decimal TotalWorkingDays { get; set; }
            public decimal TotalOff { get; set; }

        }


        public class SalaryViewModel
        {
            public string Department { get; set; }
            public int DepartmentId { get; set; } = 0;
            public string Month { get; set; }
            public int? iMonth { get; set; }
            public string Year { get; set; }
            public int? iYear { get; set; }
            public IEnumerable<SelectListItem> SelectListDepartments { get; set; }
            public SelectList SelectListMonths { get; set; }
            public SelectList SelectListYears { get; set; }
            public List<SalaryInfo> ListSalaryInfo { get; set; }
        }


        public class SalarySpecialAllowanceDTO
        {
            public int? Id { get; set; }
            public int? EmpId { get; set; }
            public string? EmpName { get; set; }
            public string? DeptName { get; set; }
            public string? EmpCode { get; set; }
            public string? Designation { get; set; }
            public string? Month { get; set; }
            public int? Year { get; set; }
            public decimal Amount { get; set; }
            public string? Remarks { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }



        public class SalaryAdjustmentDTO
        {
            public int? Id { get; set; }
            public int? EmpId { get; set; }
            public string? EmpCode { get; set; }
            public string? EmpName { get; set; }
            public string? Designation { get; set; }
            public string? Month { get; set; }
            public int? Year { get; set; }
            public int AdjustType { get; set; }
            public decimal AdjustAmount { get; set; }
            public string Remarks { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
        }



        public class SalaryMasterDTO
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string SalType { get; set; }
            public decimal Rate { get; set; }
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
            public bool? IsActive { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }

            public DateTime? EffectiveTo { get; set; }
            public DateTime? EffectiveFrom { get; set; }
            public int? SalTransactionId { get; set; }

            public List<SalaryMasterTransaction> SalaryTransactions { get; set; }
            public decimal? Basic { get; set; }
        }



        public class DoWoMasterDTO
        {            
            public int Id { get; set; }
            public string EmpCode { get; set; }
            public string EmpName { get; set; }
            public int? EmpId { get; set; }         
            public string OrderType { get; set; }       
            public long OrderNo { get; set; }    
            public string OrderItemNo { get; set; }          
            public decimal? Rate { get; set; }       
            public DateTime? ValidFrom { get; set; }       
            public DateTime? ValidTo { get; set; }
            public bool IsActive { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
        }


        public class OrderDTO
        {
            public int Id { get; set; }
            public string OrderNo { get; set; }
            public string OrderCode { get; set; }
            public string OrderType { get; set; }
            public int DeptId { get; set; }
            public int VendorId { get; set; }
            public int CompanyId { get; set; }
            public int ClientId { get; set; }
            public decimal? Rate { get; set; }
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool IsActive { get; set; }
            public ICollection<OrderItemDTO> OrderItems { get; set; }
        }


        public class OrderItemDTO
        {
            public int Id { get; set; }
            public int OrderId { get; set; }
            public string ItemNo { get; set; }
            public string ItemCode { get; set; }
            public string Name { get; set; }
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
        }

        // Model to return two PDFs
        public class SalaryPdfResult
        {
            public byte[] BankOfBarodaPdf { get; set; }
            public byte[] OtherBanksPdf { get; set; }
        }
              
        public class OrderSearchVM
        {
            public int? DeptId { get; set; }      
            public int? CompanyId { get; set; }
            public int? ClientId { get; set; }
            public string? OrderNo { get; set; }
            public string? OrderType { get; set; }
            public int PageNumber { get; set; } = 1;
            public int PageSize { get; set; } = 10;
        }


        public class DocumentMasterDTO
        {       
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



            public bool? IsApplicable { get; set; }          // checkbox
            public DateTime? IssueDate { get; set; }
            public DateTime? ExpiryDate { get; set; }
            public string? FilePath { get; set; }
            public string? FileName { get; set; }
            public string? DocumentNo { get; set; }            
        }










        #endregion

        public class AttendanceEmailRequest
        {
            public List<int> EmpIds { get; set; }
            public string Month { get; set; }
            public int Year { get; set; }
        }


        #region Auth
        // ViewModels/AccountDtos.cs
        public class ForgotUsernameDto { public string Email { get; set; } }
        public class ForgotPasswordDto { public string Email { get; set; } }
        //public class ResetPasswordDto { public string Email, Token, NewPassword, ConfirmPassword; }
        public class ResetPasswordDto
        {
            public string Username { get; set; }
            public string OldPassword { get; set; }
            public string NewPassword { get; set; }
            public string Otp { get; set; }
        }


        public class UpdatePasswordDto
        {
            public string Username { get; set; }
            public string NewPassword { get; set; }
            public string Otp { get; set; }
        }

        public class OtpRequestDto { public string Email { get; set; } }
        public class OtpVerifyDto
        {
            public string Email { get; set; }
            public string OtpCode { get; set; }
        }
        public class RegisterVM
        {
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string Email { get; set; }
            public string Password { get; set; }
        }

        public class UpdateUserVM
        {
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string Email { get; set; }
        }

        public class RoleAssignVM
        {
            public string UserId { get; set; }
            public List<string> Roles { get; set; }
        }

        public class ApiResponse<T>
        {
            public bool Success { get; set; }
            public string Message { get; set; }
            public T? Data { get; set; }
            public object? Errors { get; set; }

            public ApiResponse(bool success, string message = "", T? data = default, object? errors = null)
            {
                Success = success;
                Message = message;
                Data = data;
                Errors = errors;
            }
        }

        public class EmailRequest
        {
            public string Name { get; set; }
            public string Email { get; set; }
            public string Subject { get; set; }
            public string Message { get; set; }
        }


        public class HRMasterMappingDto
        {
            public int? TenantId { get; set; }
            public string? TenantName { get; set; }
            public int? ClientId { get; set; }
            public string? ClientName { get; set; }
            public int? CompanyId { get; set; }
            public string? CompanyName { get; set; }
            public int? DeptId { get; set; }
            public string? DepartmentName { get; set; }
            public int? ProjectId { get; set; }
            public string? ProjectName { get; set; }
            public int? EmployeeId { get; set; }
            public string? EmployeeName { get; set; }
            public int? OrderId { get; set; }
            public string? OrderNo { get; set; }
            public string? OrderCode { get; set; }
            public string? OrderType { get; set; }
            public int? OrderItemId { get; set; }
            public string? ItemNo { get; set; }
            public string? ItemCode { get; set; }
            public string? OrderItemName { get; set; }
            public string? OrderItemDescription { get; set; }
            public decimal? OrderItemRate { get; set; }
        }


        public class OrderBillingDTO
        {
            public int Id { get; set; }
            public string BillNo { get; set; }
            public int CompanyId { get; set; }
            public string Company { get; set; }
            public int ClientId { get; set; }
            public string Client { get; set; }
            public int DeptId { get; set; }
            public string Department { get; set; }
            public string OrderNo { get; set; }
            public int OrderId { get; set; }
            public decimal OrderValue { get; set; }
            public DateTime? BillDate { get; set; }
            public decimal BillAmount { get; set; }
            public decimal GstAmount { get; set; }
            public int StatusCode { get; set; }
            public string Status { get; set; }
            public decimal TotalBillingAmount { get; set; }
            public string Remarks { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public List<OrderBillingItemDTO> OrderBillingItems { get; set; }
            public List<OrderBillingTransactionDTO> OrderBillingTransactions { get; set; }

            public decimal? CGSTAmount { get; set; }
            public decimal? SGSTAmount { get; set; }
            public decimal? CGSTPerc { get; set; }
            public decimal? SGSTPerc { get; set; }
            public decimal? IGSTAmount { get; set; }
            public decimal? IGSTPerc { get; set; }

            public DateTime BillDateFrom { get; set; }
            public DateTime? BillDateTo { get; set; }
        }


        public class OrderBillingAddDTO
        {
            public int? Id { get; set; }
            public string BillNo { get; set; }
            public int? CompanyId { get; set; }     
            public int? ClientId { get; set; }  
            public int? DeptId { get; set; }       
            public int? OrderId { get; set; }
            public decimal? OrderValue { get; set; }
            public DateTime? BillDate { get; set; }
            public DateTime BillDateFrom { get; set; }
            public DateTime? BillDateTo { get; set; }
            public decimal? BillAmount { get; set; }
            public decimal? GstAmount { get; set; } 
            public decimal? TotalBillingAmount { get; set; }
            public string Remarks { get; set; } 
            public bool? IsActive { get; set; }
            public List<OrderBillingItemAddDTO> OrderBillingItems { get; set; }



            public decimal? CGSTPerc { get; set; }
            public decimal? SGSTPerc { get; set; }
            public decimal? IGSTPerc { get; set; }

            public decimal? CGSTAmount { get; set; }
            public decimal? SGSTAmount { get; set; }
            public decimal? IGSTAmount { get; set; }
        }


        public class OrderBillingItemDTO
        {
            public int Id { get; set; }
            public int OrderBillingId { get; set; }
            public string ItemNo { get; set; }
            public int? OrderItemId { get; set; }            
            public string Description { get; set; }
            public decimal Rate { get; set; }
            public decimal Amount { get; set; }
            public string UOM { get; set; }
            public decimal TotalBillingAmount { get; set; }
            public string Remarks { get; set; }
            public string? CreatedBy { get; set; }
            public DateTime? CreatedDate { get; set; }
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public decimal? Quantity { get; set; }            
        }


        public class OrderBillingItemAddDTO
        {
            public int? Id { get; set; }
            public int OrderBillingId { get; set; }
            public int OrderItemId { get; set; }
            public string ItemNo { get; set; }
            public string Description { get; set; }
            public decimal Rate { get; set; }
            public decimal Amount { get; set; }
            public string UOM { get; set; }
            public decimal TotalBillingAmount { get; set; }
            public string Remarks { get; set; }          
            public bool? IsActive { get; set; }

            public decimal? Quantity { get; set; }
        }


        public class OrderBillingStatusDTO
        {       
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


        public class OrderBillingTransactionDTO
        {       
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



        public class OrderItemAttendanceDTO
        {
            public int Id { get; set; }
            public int OrderItemId { get; set; }
            public int OrderId { get; set; }
            public string ItemNo { get; set; }
            public string ItemCode { get; set; }         
            public decimal? Rate { get; set; }
            public decimal? TotalQty { get; set; }
            public decimal? TotalAttendacePrsDays { get; set; }
         
        }


        public class SalaryDashboardViewModel
        {
            public decimal TotalNetPaid { get; set; }
            public decimal TotalPF { get; set; }
            public decimal TotalESIC { get; set; }
            public decimal TotalDeduction { get; set; }

            public List<SalaryInfo> ListSalaryInfo { get; set; }
        }



       public class OrderBillingPaymentAdviceDTO
        {        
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
            public decimal? PaymentReceivedAmount { get; set; }
            public DateTime? PaymentDate { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public bool? IsActive { get; set; }
            public string Remarks { get; set; }            
            public ICollection<OrderBillingPayAdviceItemDTO> AdviceItems { get; set; }
        }



        public class OrderBillingPayAdviceItemDTO
        {     
            public int Id { get; set; }
            public int OrderBillingPayAdviceId { get; set; }
            public int OrderBillingId { get; set; }
            public string OrderBillingNo { get; set; }
            public int StatusCode { get; set; }
            public decimal? OrderBillAmount { get; set; }
            public decimal? PaymentAmount { get; set; }
            public decimal? TDSAmount { get; set; }
            public decimal? OtherDeductionAmount { get; set; }
            public decimal? NetBillPaymentAmount { get; set; }
            public DateTime? PaymentReceivedDate { get; set; }
            public DateTime? PaymentDate { get; set; }
            public string CreatedBy { get; set; }
            public DateTime CreatedDate { get; set; } = DateTime.Now;
            public string? UpdatedBy { get; set; }
            public DateTime? UpdatedDate { get; set; }
            public DateTime? OrderBillDate { get; set; }            
            public bool? IsActive { get; set; }

            public string Remarks { get; set; }
        }

        public class PaymentAdviceAddDTO
        {
            public int? Id { get; set; }
            public string PaymentDocNo { get; set; }
            public string BankRefNo { get; set; }
            public string PaymentReceivedACNo { get; set; }
            public string PaymentUTRNo { get; set; }
            public decimal? PaymentAmount { get; set; }
            public decimal? PaymentReceivedAmount { get; set; }
            public string PaymentCurrency { get; set; }
            public string PaymentAdviceDocPath { get; set; }
            public decimal? TDSAmount { get; set; }
            public decimal? OtherDeductionAmount { get; set; }
            public decimal? NetBillPaymentAmount { get; set; }
            public DateTime? PaymentReceivedDate { get; set; }  
            public bool? IsActive { get; set; }
            public string Remarks { get; set; }
            public ICollection<OrderBillingPayAdviceItemDTO> AdviceItems { get; set; }
        }

        public class PayAdviceAddItemDTO
        {
            public int? Id { get; set; }
            public int? OrderBillingPayAdviceId { get; set; }
            public int? OrderBillingId { get; set; }
            public string? OrderBillingNo { get; set; }
            public decimal? OrderBillAmount { get; set; }
            public decimal? PaymentAmount { get; set; }
            public decimal? TDSAmount { get; set; }
            public decimal? OtherDeductionAmount { get; set; }
            public decimal? NetBillPaymentAmount { get; set; }
            public DateTime? PaymentReceivedDate { get; set; }
            public DateTime? PaymentDate { get; set; }
            public bool? IsActive { get; set; }
            public string Remarks { get; set; }
        }

        #endregion

        #region Dashboard

        public class SalaryDashboardFilters
        {
            public int? DepartmentId { get; set; }
            public int? EmpId { get; set; }

            // Salary Period Filters
            public string FromMonth { get; set; }   // "April"
            public int? FromYear { get; set; }

            public string ToMonth { get; set; }     // "March"
            public int? ToYear { get; set; }

            // Quick Filters
            public bool ThisMonth { get; set; }
            public bool LastMonth { get; set; }
            public bool FinancialYear { get; set; }
            // 🔥 Pagination metadata
            public int TotalRecords { get; set; }
            public int PageNumber { get; set; }
            public int PageSize { get; set; }
        }


        public class SalaryDashboardSummary
        {
            public decimal TotalGrossSalary { get; set; }
            public decimal TotalNetSalary { get; set; }

            public decimal TotalPFEmployee { get; set; }
            public decimal TotalPFEmployer { get; set; }

            public decimal TotalESICEmployee { get; set; }
            public decimal TotalESICEmployer { get; set; }

            public decimal TotalTDS { get; set; }
            public decimal TotalProfessionalTax { get; set; }

            public decimal TotalDeductions { get; set; }
        }

        public class SalaryDashboardRow
        {
            public int EmpId { get; set; }
            public string EmpCode { get; set; }
            public string EmployeeName { get; set; }

            public string SalMonth { get; set; }
            public int SalYear { get; set; }

            public decimal GrossSalary { get; set; }
            public decimal NetSalary { get; set; }

            public decimal PFEmployee { get; set; }
            public decimal PFEmployer { get; set; }

            public decimal ESICEmployee { get; set; }
            public decimal ESICEmployer { get; set; }

            public decimal TDS { get; set; }
            public decimal ProfessionalTax { get; set; }
        }

        public class SalaryDashboardResponse
        {
            public SalaryDashboardSummary Summary { get; set; }
            public List<SalaryDashboardRow> Details { get; set; }

            // 🔥 Pagination metadata
            public int TotalRecords { get; set; }
            public int PageNumber { get; set; }
            public int PageSize { get; set; }
        }


        public class OrderAdviceDashboardFilters
        {
            public int? DepartmentId { get; set; }        

            // Salary Period Filters
            public string FromMonth { get; set; }   // "April"
            public int? FromYear { get; set; }

            public string ToMonth { get; set; }     // "March"
            public int? ToYear { get; set; }

            // Quick Filters
            public bool ThisMonth { get; set; }
            public bool LastMonth { get; set; }
            public bool FinancialYear { get; set; }
            // 🔥 Pagination metadata
            public int TotalRecords { get; set; }
            public int PageNumber { get; set; }
            public int PageSize { get; set; }
            public string Status { get; set; }
            public string PaymentStatus { get; set; }
            public string BillNo { get; set; }

            public string OrderNo { get; set; }
            public int? PendingAge { get; set; }
            public string PaymentDocNo { get; set; }            
        }


        //public class OrderBillingDashboardResponse
        //{         
        //    public OrderDashboardSummary OrderSummary { get; set; }

        //    public PaymentAdviceDashboardSummary AdviceSummary { get; set; }
        //    public List<SalaryDashboardRow> Details { get; set; }


        //    public List<OrderDashboardRow> OrderDetails { get; set; }

        //    public List<PaymentAdviceDashboardRow> AdviceDetails { get; set; }

        //    // 🔥 Pagination metadata
        //    public int TotalRecords { get; set; }
        //    public int PageNumber { get; set; }
        //    public int PageSize { get; set; }
        //}

        public class OrderBillingDashboardResponse
        {
            public OrderDashboardSummary OrderSummary { get; set; }
            public PaymentAdviceDashboardSummary AdviceSummary { get; set; }

            public List<OrderDashboardRow> OrderDetails { get; set; }
            public List<PaymentAdviceDashboardRow> AdviceDetails { get; set; }

            // Pagination (SEPARATE)
            public int OrderTotalRecords { get; set; }
            public int AdviceTotalRecords { get; set; }

            public int PageNumber { get; set; }
            public int PageSize { get; set; }
        }


        public class OrderDashboardSummary
        {
            public decimal TotalPendingBill { get; set; }
            public decimal TotalPendingBillAmount { get; set; }
            public decimal TotalPendingGSTAmount { get; set; }
            public decimal TotalPendingNetBillAmount { get; set; }
            public decimal TotalClosedBill { get; set; }
            public decimal TotalClosedBillAmount { get; set; }
            public decimal TotalClosedGSTAmount { get; set; }
            public decimal TotalClosedNetBillAmount { get; set; }         
        }




        public class PaymentAdviceDashboardSummary
        {
            public decimal TotalPaymentAmount { get; set; }
            public decimal TotalTDSAmount { get; set; }
            public decimal TotalOtherDeductionAmount { get; set; }
            public decimal TotalNetBillPaymentAmount { get; set; }
          
        }

        public class OrderDashboardRow
        {
            public int Id { get; set; }
            public string BillNo { get; set; }
            public string BillPaymentDocNo { get; set; }            
            public DateTime? BillDateTo { get; set; }
            public DateTime? BillDateFrom { get; set; }
            public DateTime? BillDate { get; set; }
            public DateTime? PaymentReceivedDate { get; set; }
            public int OrderId { get; set; }
            public string OrderNo { get; set; }


            public int CompanyId { get; set; }
            public string Company { get; set; }

            public int ClientId { get; set; }
            public string Client { get; set; }
            public int DeptId { get; set; }
            public string Department { get; set; }
            public string Status { get; set; }            
            public decimal TotalPendingBill { get; set; }
            public decimal TotalPendingBillAmount { get; set; }
            public decimal TotalReceivedBillAmount { get; set; }

            public decimal TotalPendingGSTAmount { get; set; }
            public decimal TotalPendingNetBillAmount { get; set; }
            public decimal TotalClosedBill { get; set; }
            public decimal TotalClosedBillAmount { get; set; }
            public decimal TotalClosedGSTAmount { get; set; }
            public decimal TotalClosedNetBillAmount { get; set; }

            public string OrderPendingAge { get; set; }
        }


        public class PaymentAdviceDashboardRow
        {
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
        }

        #endregion

        #region Document Template master

        public class DocumentTemplateMasterDTO
        {            
            public int? Id { get; set; }
            public string? Name { get; set; }
            public string DocumentContent { get; set; }
        }


        public class EmployeePdfModel
        {
            public string EmpName { get; set; }
            public string EmpCode { get; set; }
            public string Designation { get; set; }
            public string Department { get; set; }
            public DateTime JoiningDate { get; set; }
            public DateTime? RelievingDate { get; set; }
        }
        #endregion

    }
}
