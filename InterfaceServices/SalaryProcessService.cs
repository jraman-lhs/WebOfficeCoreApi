using ClosedXML.Excel;
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Spreadsheet;
using iTextSharp.text;
using iTextSharp.text.pdf;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;
using static Org.BouncyCastle.Math.EC.ECCurve;
using Document = iTextSharp.text.Document;
using Font = iTextSharp.text.Font;
using Rectangle = iTextSharp.text.Rectangle;

namespace LHS_WEB_API.InterfaceServices
{
    public class SalaryProcessService : ISalaryProcessService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmployeeService> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHostEnvironment _env;
        private readonly ICurrentUserService _appUserService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        public SalaryProcessService(ApplicationDbContext context,
                                   ILogger<EmployeeService> logger,
                                   UserManager<ApplicationUser> userManager,
                                   RoleManager<IdentityRole> roleManager,
                                   IHttpContextAccessor httpContextAccessor,
                                   IWebHostEnvironment env,
                                   ICurrentUserService appUserService,
                                   IEmailService emailService,
                                   IConfiguration configuration)
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
            _roleManager = roleManager;
            _httpContextAccessor = httpContextAccessor;
            _env = env;
            _appUserService = appUserService;
            _emailService = emailService;
            _configuration = configuration;
        }

        public async Task<ApiResult> ProcessSalary(List<EmployeeAttendanceDTO> attendanceModels)
        {
            var result = new ApiResult();

            if (attendanceModels == null || !attendanceModels.Any())
            {
                result.IsSuccessful = false;
                result.Message = "No attendance data found.";
                return result;
            }

            int savedCount = 0;

            foreach (var model in attendanceModels)
            {
                if (model.EmpId > 0)
                {
                    var empSal = ProcessSalary(model.EmpId, model.Month, model.Year); // keep existing sync version
                    //empSal.CreatedBy = _appUserService.UserId;
                    empSal.EmpSalary.CreatedDate = DateTime.Now;
                    empSal.EmpSalary.IsActive = true;

                    await _context.EmployeeSalaries.AddAsync(empSal.EmpSalary);
                }
            }

            try
            {
                int rowsAffected = await _context.SaveChangesAsync();

                if (rowsAffected > 0)
                {
                    savedCount = rowsAffected;

                    // After saving, send slips
                    foreach (var e in attendanceModels)
                    {
                        var empSalId = await _context.EmployeeSalaries
                            .Where(w => w.SalYear == e.Year && w.SalMonth == e.Month && w.EmpId == e.EmpId && w.IsActive)
                            .Select(s => s.Id)
                            .FirstOrDefaultAsync();

                        // Optionally call SendSalarySlipAsync(empSalId);

                    }

                    result.IsSuccessful = true;
                    result.Message = "Salary processed successfully!";
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "No salaries were processed.";
                }
            }
            catch (SqlException ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to process salary. Please try again. " + ex.Message;
            }

            return result;
        }


        //public async Task<ApiResult> ProcessSalary(List<EmployeeAttendanceDTO> attendanceModels)
        //{
        //    var res = 0;
        //    var result = new ApiResult();
        //    var currentTime = DateTime.Now;

        //    int savedCount = 0;
        //    int totalEmp = 0;

        //    if (attendanceModels.Any())
        //    {
        //        foreach (var model in attendanceModels)
        //        {
        //            if (model.EmpId > 0)
        //            {
        //                var empSal = ProcessSalary(model.EmpId, model.Month, model.Year);
        //                empSal.EmpSalary.CreatedDate = DateTime.Now;
        //                empSal.EmpSalary.IsActive = true;
        //                _context.EmployeeSalaries.Add(empSal.EmpSalary);
        //            }
        //        }

        //        try
        //        {
        //            int rowsAffected = _context.SaveChanges();
        //            if (rowsAffected > 0)
        //                savedCount += rowsAffected;
        //            foreach (var e in attendanceModels)
        //            {
        //                var empSalId = _context.EmployeeSalaries.Where(w => w.SalYear == e.Year && w.SalMonth == e.Month && w.EmpId == e.EmpId && w.IsActive).Select(s => s.Id).FirstOrDefault();
        //                //give here call to send salary slip.
        //                //SendSalarySlip(empSalId);
        //            }
        //        }
        //        catch (SqlException ex)
        //        {
        //            //if (Helpers.WriteExceptionsToEventLog) { Helpers.WriteToEventLog(ex, "SaveEmployeesSalary()"); }                   
        //            //else throw;
        //            result.IsSuccessful = false;
        //            result.Message = "Failed to process salary. Please try again." + ex.Message;
        //            return result;
        //        }
        //    }
        //    else
        //    {
        //        res = 0;
        //    }

        //    if (res > 0)
        //    {
        //        result.IsSuccessful = true;
        //        result.Message = result.IsSuccessful ? "Salary processed successfully!" : "Failed to process salary. Please try again.";
        //        return result;
        //    }
        //    else
        //    {
        //        result.IsSuccessful = false;
        //        result.Message = "Failed to process salary. Please try again.";
        //        return result;
        //    }
        //}


        public SalaryInfo ProcessSalary(int EmpID, string Month, int Year)
        {
            try
            {
                SalaryInfo salaryInfo = new SalaryInfo();
                EmployeeSalary empSalary = new EmployeeSalary();
                int iMonth = DateTime.ParseExact(Month, "MMMM", CultureInfo.CurrentCulture).Month;

                var empAttend = _context.EmployeeAttendances.Where(a => a.EmpId == EmpID && a.Month.ToLower() == Month.ToLower() && a.Year == Year && a.IsActive).FirstOrDefault();
                Employee employee = _context.Employees.Find(EmpID);
                if (employee != null && employee.IsActive == true && empAttend != null)
                {
                    EmployeeBank employeeBank = _context.EmployeeBankDetails.Where(b => b.EmpId == employee.Id && b.IsActive == true).FirstOrDefault();
                    if (employeeBank != null && employee.SalMasterId.HasValue)
                    {
                        empSalary.BankName = employeeBank.Bank;
                        empSalary.BankBranch = employeeBank.Branch;
                        empSalary.BankACNo = employeeBank.ACNo;
                        empSalary.BankIFSC = employeeBank.IFSC;

                        //SalaryMaster salaryMaster = _context.SalaryMasters.Where(w => w.IsActive == true && w.Id == employee.SalMasterId.Value).FirstOrDefault();

                        int lastDayVal = DateTime.DaysInMonth(Year, iMonth);
                        DateTime salaryDate = new DateTime(Year, iMonth, lastDayVal);


                        var salaryMaster = _context.SalaryMasterTransactions
                                            .Where(smt => smt.SalaryMasterId == employee.SalMasterId.Value
                                                          && smt.EffectiveFrom <= salaryDate
                                                          && (smt.EffectiveTo == null || smt.EffectiveTo >= salaryDate)
                                                          && smt.IsActive)
                                            .OrderByDescending(smt => smt.EffectiveFrom)
                                            .FirstOrDefault();                        

                        if (salaryMaster != null)
                        {
                            empSalary.SalType = salaryMaster.SalType;
                            decimal payableSalary = 0;
                            decimal totalScaleAllowance = 0;
                            decimal totalAllowance = 0;
                            empSalary.Perc = 0;
                            if (empSalary.SalType == "DO")
                            {
                                int lastDay = DateTime.DaysInMonth(Year, iMonth);
                                string strDate = string.Format("{0}/{1}/{2}", lastDay, iMonth, Year);
                                DateTime pDate = DateTime.ParseExact(strDate, "d/M/yyyy", CultureInfo.CurrentCulture);
                                var doMaster = _context.DoWoMasters.Where(d => d.EmpId == employee.Id && pDate >= d.ValidFrom.Value && pDate <= d.ValidTo.Value && d.IsActive).FirstOrDefault();
                                if (doMaster != null)
                                {
                                    empSalary.DoNo = doMaster.OrderNo;
                                    empSalary.DoRate = doMaster.Rate;
                                    if (employee.Com_perc_type == "Percentage")
                                    {
                                        empSalary.Perc = Math.Round((decimal)(100 - employee.Com_perc), 2);
                                        payableSalary = (empSalary.Perc.Value * doMaster.Rate.Value) / 100;
                                    }
                                    else if (employee.Com_perc_type == "Value")
                                    {
                                        payableSalary = (decimal)doMaster.Rate.Value - (decimal)employee.Com_perc;
                                    }
                                    else if (employee.Com_perc_type == "NA" || string.IsNullOrEmpty(employee.Com_perc_type))
                                    {
                                        payableSalary = doMaster.Rate.Value;
                                    }
                                }
                            }
                            else if (empSalary.SalType == "WAGES")
                            {
                                payableSalary = salaryMaster.Rate;
                            }
                            else if (empSalary.SalType == "FIXED")
                            {
                                if (employee.Com_perc_type == "Percentage" && employee.GrossSalary.HasValue)
                                {
                                    empSalary.Perc = Math.Round((decimal)(100 - employee.Com_perc), 2);
                                    payableSalary = (empSalary.Perc.Value * employee.GrossSalary.Value) / 100;
                                }
                                else if (employee.Com_perc_type == "Value" && employee.GrossSalary.HasValue)
                                {
                                    payableSalary = (decimal)employee.GrossSalary.Value - (decimal)employee.Com_perc;
                                }
                                else if (employee.Com_perc_type == "NA" || string.IsNullOrEmpty(employee.Com_perc_type))
                                {
                                    payableSalary = employee.GrossSalary.HasValue ? employee.GrossSalary.Value : 0;
                                }
                            }
                            empSalary.WorkDays = 26;
                            empSalary.EmpId = employee.Id;
                            empSalary.EmpCode = employee.EmpCode;

                            var leaveCount = _context.EmployeeAttendanceDaily.Where(a => a.EmpId == EmpID && a.AttendanceStatus == "Leave" && a.AttendanceDate.Month == iMonth && a.AttendanceDate.Year == Year && a.IsActive).Count();
                            var nhPresentCount = _context.EmployeeAttendanceDaily.Where(a => a.EmpId == EmpID && a.AttendanceStatus == "NH/P" && a.AttendanceDate.Month == iMonth && a.AttendanceDate.Year == Year && a.IsActive).Count();
                            var nhAbsentCount = _context.EmployeeAttendanceDaily.Where(a => a.EmpId == EmpID && a.AttendanceStatus == "NH/A" && a.AttendanceDate.Month == iMonth && a.AttendanceDate.Year == Year && a.IsActive).Count();
                            var offdayCount = _context.EmployeeAttendanceDaily.Where(a => a.EmpId == EmpID && a.AttendanceStatus == "Off" && a.AttendanceDate.Month == iMonth && a.AttendanceDate.Year == Year && a.IsActive).Count();
                            // var nhCount = 0;
                            //if (nhPresentCount > 0 )
                            //{
                            //    nhCount = nhPresentCount;
                            //}
                            //if (nhAbsentCount > 0)
                            //{
                            //    nhCount = nhCount + nhAbsentCount;
                            //}

                            // --- Week Off Calculation Based on EmployeeWODMaster ---
                            // Added: 11 Nov 2023 (Updated to use numeric WODNo)

                            int daysInMonth = DateTime.DaysInMonth(Year, iMonth);

                            // Fetch all active week-off days for this employee (stored as numbers)
                            var wodNumbers = _context.EmployeeWODMasters
                                .Where(x => x.EmpId == EmpID && x.IsActive)
                                .Select(x => x.WODNo)
                                .ToList();

                            // Count how many week-off days fall in the selected month
                            int weekOffCount = 0;
                            for (int day = 1; day <= daysInMonth; day++)
                            {
                                var currentDate = new DateTime(Year, iMonth, day);
                                int currentDayNo = (int)currentDate.DayOfWeek;  // Sunday=0 ... Saturday=6

                                if (wodNumbers.Contains(currentDayNo))
                                    weekOffCount++;
                            }

                            //commented and allowed to manpluate off day in attendance by monthly .
                            //decimal totalExpectedWorkDays = daysInMonth - weekOffCount;
                            //if (offdayCount > 5 && wodNumbers.Count() < 2)
                            //{
                            //    offdayCount = 5;
                            //}
                            //if (wodNumbers.Count() == 2)
                            //{
                            //    if (offdayCount > 8)
                            //    {
                            //        offdayCount = 9;
                            //    }                               
                            //}
                            decimal totalExpectedWorkDays = daysInMonth - offdayCount;

                            decimal extraDaysAllownaceCount = 0;
                            decimal extraAllowanceAmount = 0;
                            if (empAttend != null && empAttend.PrsDays > -1)
                            {
                                //on the below prssent day, salary is calculated as taking this total attendance day for salary.s
                                var totalnhPrsCount = 0;
                                if (nhPresentCount > 0)
                                {
                                    totalnhPrsCount = (nhPresentCount * 2);
                                }
                                empSalary.PrsDay = empAttend.PrsDays + leaveCount + nhAbsentCount + totalnhPrsCount;
                                //empSalary.WorkDays = (empAttend.TotalDays - empAttend.OffDays);                           
                                empSalary.WorkDays = totalExpectedWorkDays;

                                //get those department for which all presnet day will considered for calculating pf esi and all.
                                //like 1.CRM,2.CRM BARA,3.SAMPARK                                                         
                                var deptIdList = _context.Departments
                                                    .Where(d => d.IsStatutoryBasedOnPresentDays == true && d.IsActive)
                                                    .Select(d => d.Id)
                                                    .ToList();

                                if (empSalary.WorkDays == empSalary.PrsDay)
                                {
                                    //no change in work days.
                                    empSalary.WorkDays = totalExpectedWorkDays;
                                }
                                else if (empSalary.PrsDay > empSalary.WorkDays && !deptIdList.Contains((int)employee.DeptId))
                                {
                                    //if done more days then check if nh ispresent on month                                 
                                    if (nhPresentCount > 0 || nhAbsentCount > 0)
                                    {
                                        var totalnhCount = nhPresentCount + nhAbsentCount;
                                        decimal extraDays = empSalary.PrsDay - empSalary.WorkDays;
                                        if (extraDays > 0)
                                        {
                                            //first subtract nh days from present days
                                            decimal extradaytodeducetincasenh = 0;
                                            if (nhPresentCount > 0)
                                            {
                                                //if presnt in nationlai holiday then nationholiday one count will be deducted first
                                                extradaytodeducetincasenh = extraDays - nhPresentCount;
                                            }
                                            else
                                            {
                                                extradaytodeducetincasenh = extraDays;
                                            }

                                            empSalary.PrsDay = empSalary.PrsDay - extradaytodeducetincasenh;

                                            //here on final presnt day calculated above pf esi should calculate.

                                            //and if extradaytodeducetincasenh is > 0 left then add to special allowance
                                            if (extradaytodeducetincasenh > 0)
                                            {
                                                //entry to special allowance
                                                decimal extraAmount = Math.Round(salaryMaster.Rate * extradaytodeducetincasenh, 2, MidpointRounding.AwayFromZero);

                                                extraDaysAllownaceCount = extradaytodeducetincasenh;
                                                extraAllowanceAmount = extraAmount;
                                                //now from here calculated days and amount will be added to special allowance table after saving salary record.
                                            }
                                        }
                                    }
                                    else if (nhPresentCount == 0 && nhAbsentCount == 0)
                                    {
                                        //in this case all extra days will be added to special allowance table.

                                        decimal extraDays = empSalary.PrsDay - empSalary.WorkDays;
                                        if (extraDays > 0)
                                        {
                                            empSalary.PrsDay = empSalary.PrsDay - extraDays;
                                            //entry to special allowance
                                            decimal extraAmount = Math.Round(salaryMaster.Rate * extraDays, 2, MidpointRounding.AwayFromZero);
                                            //insert to special allowancea table
                                            extraDaysAllownaceCount = extraDays;
                                            extraAllowanceAmount = extraAmount;

                                            //now from here calculated days and amount will be added to special allowance table after saving salary record.
                                        }

                                    }

                                    if (extraDaysAllownaceCount > 0 && extraAllowanceAmount > 0)
                                    {
                                        //insert to special allowancea table
                                        // Create a new SalarySpecialAllowance record
                                        SalarySpecialAllowance specialAllowance = new SalarySpecialAllowance
                                        {
                                            EmpId = employee.Id,
                                            EmpCode = employee.EmpCode,
                                            Month = Month,
                                            Year = Year,
                                            Amount = extraAllowanceAmount,
                                            Remarks = $"Extra days allowance for {extraDaysAllownaceCount} days in {Month}-{Year}",
                                            CreatedBy = _appUserService.UserId, // or current user if you track that
                                            CreatedDate = DateTime.Now,
                                            IsActive = true
                                        };

                                        // Check if already exists to avoid duplicates
                                        var existingAllowance = _context.SalarySpecialAllowances
                                            .FirstOrDefault(a => a.EmpId == employee.Id && a.Month.ToLower() == Month.ToLower() && a.Year == Year && a.IsActive);

                                        if (existingAllowance == null)
                                        {
                                            _context.SalarySpecialAllowances.Add(specialAllowance);
                                            _context.SaveChanges();
                                        }
                                        else
                                        {
                                            // Optionally update existing allowance amount
                                            existingAllowance.Amount += extraAllowanceAmount;
                                            existingAllowance.UpdatedBy = _appUserService.UserId;
                                            existingAllowance.UpdatedDate = DateTime.Now;
                                            _context.SaveChanges();
                                        }
                                    }
                                }
                            }
                            else
                            {
                                empSalary.PrsDay = 0;
                            }
                            empSalary.Rate = salaryMaster.Rate;
                            salaryInfo.PF_Perc_Employee = salaryMaster.PF_Perc_Employee;
                            salaryInfo.PF_Perc_Employer = salaryMaster.PF_Perc_Employer;
                            salaryInfo.ESI_Perc_Employee = salaryMaster.ESI_Perc_Employee;
                            salaryInfo.ESI_Perc_Employer = salaryMaster.ESI_Perc_Employer;
                            if (empSalary.WorkDays != 0)
                            {
                                if (salaryMaster.SalType == "WAGES" && empAttend.ExtraDays > 0)
                                {
                                    empSalary.Qty = Math.Round((empSalary.PrsDay + empAttend.ExtraDays) / empSalary.WorkDays, 3);
                                }
                                else
                                {
                                    empSalary.Qty = Math.Round(empSalary.PrsDay / empSalary.WorkDays, 3);
                                }
                            }
                            else
                            {
                                empSalary.Qty = 0;
                            }
                            empSalary.Scale_Amt = Math.Round(payableSalary, 2);
                            empSalary.Amt = Math.Round(payableSalary * empSalary.Qty, 2);

                            if (salaryMaster.Rate <= 0 && salaryMaster.Basic > 0)
                            {
                                //fixed type
                                empSalary.Scale_Basic = Math.Round((decimal)salaryMaster.Basic, 2, MidpointRounding.AwayFromZero);
                                empSalary.Basic = Math.Round((decimal)salaryMaster.Basic * empSalary.Qty, 2, MidpointRounding.AwayFromZero);
                            }
                            else
                            {
                                //wages type
                                empSalary.Scale_Basic = Math.Round(salaryMaster.Rate * empSalary.WorkDays, 2, MidpointRounding.AwayFromZero);
                                empSalary.Basic = Math.Round(salaryMaster.Rate * empSalary.PrsDay, 2, MidpointRounding.AwayFromZero);
                            }

                            empSalary.Scale_DA = Math.Round(salaryMaster.Dearness_Allowance, 2, MidpointRounding.AwayFromZero);
                            empSalary.DA = Math.Round(salaryMaster.Dearness_Allowance, 2, MidpointRounding.AwayFromZero);

                            if (salaryMaster.SalType != "WAGES")
                            {
                                totalScaleAllowance = Math.Round(empSalary.Scale_Amt - empSalary.Scale_Basic, 2, MidpointRounding.AwayFromZero);
                                totalAllowance = Math.Round(empSalary.Amt - empSalary.Basic, 2, MidpointRounding.AwayFromZero);
                                empSalary.Scale_HRA = Math.Round(totalScaleAllowance * (salaryMaster.HRA_Perc / 100), 2, MidpointRounding.AwayFromZero);
                                empSalary.HRA = Math.Round(totalAllowance * (salaryMaster.HRA_Perc / 100), 2, MidpointRounding.AwayFromZero);
                                empSalary.Scale_Conv_Allow = Math.Round(totalScaleAllowance * (salaryMaster.Conveyance_Perc / 100), 2, MidpointRounding.AwayFromZero);
                                empSalary.Conv_Allow = Math.Round(totalAllowance * (salaryMaster.Conveyance_Perc / 100), 2, MidpointRounding.AwayFromZero);
                                empSalary.Scale_Edu_Allow = Math.Round(totalScaleAllowance * (salaryMaster.Education_Perc / 100), 2, MidpointRounding.AwayFromZero);
                                empSalary.Edu_Allow = Math.Round(totalAllowance * (salaryMaster.Education_Perc / 100), 2, MidpointRounding.AwayFromZero);
                            }

                            if (salaryMaster.Weekly_Allowance)
                            {
                                empSalary.Scale_Weekly_Allow = Calc_Weekly_Allowance();
                                empSalary.Weekly_Allow = Calc_Weekly_Allowance(empSalary.Qty);
                            }
                            else
                            {
                                empSalary.Scale_Weekly_Allow = 0M;
                                empSalary.Weekly_Allow = 0M;
                            }

                            if (salaryMaster.Special_Allowance)
                            {
                                if (totalScaleAllowance > 0 && totalAllowance > 0)
                                {
                                    empSalary.Scale_Spl_Allow = totalScaleAllowance - (empSalary.Scale_HRA + empSalary.Scale_Conv_Allow + empSalary.Scale_Edu_Allow + empSalary.Scale_Weekly_Allow);
                                    empSalary.Spl_Allow = Math.Round(totalAllowance - (empSalary.HRA + empSalary.Conv_Allow + empSalary.Edu_Allow + empSalary.Weekly_Allow), 2, MidpointRounding.AwayFromZero);
                                }
                                SalarySpecialAllowance salarySpecialAllowance = _context.SalarySpecialAllowances.Where(a => a.EmpId == EmpID && a.Month.ToLower() == Month.ToLower() && a.Year == Year && a.IsActive).FirstOrDefault();
                                if (salarySpecialAllowance != null && salarySpecialAllowance.Amount > 0)
                                {
                                    empSalary.Scale_Spl_Allow += salarySpecialAllowance.Amount;
                                    empSalary.Spl_Allow += salarySpecialAllowance.Amount;
                                }
                            }

                            if (salaryMaster.SalType == "WAGES" && empAttend.ExtraDays > 0)
                            {
                                empSalary.Scale_Spl_Allow += salaryMaster.Rate * empAttend.ExtraDays;
                                empSalary.Spl_Allow += salaryMaster.Rate * empAttend.ExtraDays;
                            }

                            if (salaryMaster.Earning_Advance > 0)
                            {
                                empSalary.Scale_Earning_Advance = Math.Round(empSalary.Scale_Basic * salaryMaster.Earning_Advance / 100, 0, MidpointRounding.AwayFromZero);
                                empSalary.Earning_Advance = Math.Round(empSalary.Basic * salaryMaster.Earning_Advance / 100, 0, MidpointRounding.AwayFromZero);
                            }
                            if (salaryMaster.Earning_Bonus > 0)
                            {
                                empSalary.Scale_Earning_Bonus = Math.Ceiling(empSalary.Scale_Basic * salaryMaster.Earning_Bonus / 100);
                                empSalary.Earning_Bonus = Math.Ceiling(empSalary.Basic * salaryMaster.Earning_Bonus / 100);
                            }
                            if (salaryMaster.Earning_Leave > 0)
                            {
                                empSalary.Scale_Earning_Leave = Math.Round(empSalary.Scale_Basic * salaryMaster.Earning_Leave / 100, 0, MidpointRounding.AwayFromZero);
                                empSalary.Earning_Leave = Math.Round(empSalary.Basic * salaryMaster.Earning_Leave / 100, 0, MidpointRounding.AwayFromZero);
                            }

                            if (employee.PFInd == true)
                            {
                                if (salaryMaster.SalType == "WAGES")
                                {
                                    empSalary.Scale_PF_Employee = Math.Round(empSalary.Scale_Basic * salaryMaster.PF_Perc_Employee / 100, 0, MidpointRounding.AwayFromZero);
                                    empSalary.PF_Employee = Math.Round(empSalary.Basic * salaryMaster.PF_Perc_Employee / 100, 0, MidpointRounding.AwayFromZero);
                                    empSalary.Scale_PF_Employer = 0;
                                    empSalary.PF_Employer = 0;
                                }
                                else
                                {
                                    empSalary.Scale_PF_Employee = Math.Round(empSalary.Scale_Basic * salaryInfo.PF_Perc_Employee / 100, 0, MidpointRounding.AwayFromZero);
                                    empSalary.PF_Employee = Math.Round(empSalary.Basic * salaryInfo.PF_Perc_Employee / 100, 0, MidpointRounding.AwayFromZero);
                                    empSalary.Scale_PF_Employer = Math.Round(empSalary.Scale_Basic * salaryInfo.PF_Perc_Employer / 100, 0, MidpointRounding.AwayFromZero);
                                    empSalary.PF_Employer = Math.Round(empSalary.Basic * salaryInfo.PF_Perc_Employer / 100, 0, MidpointRounding.AwayFromZero);
                                }
                            }
                            else
                            {
                                empSalary.Scale_PF_Employee = 0;
                                empSalary.PF_Employee = 0;
                                empSalary.Scale_PF_Employer = 0;
                                empSalary.PF_Employer = 0;
                            }
                            empSalary.Scale_TDS = 0;
                            empSalary.TDS = 0;
                            if (salaryMaster.Deduction_Advance > 0)
                            {
                                empSalary.Scale_Deduction_Advance = Math.Round(empSalary.Scale_Basic * salaryMaster.Deduction_Advance / 100, 0, MidpointRounding.AwayFromZero);
                                empSalary.Deduction_Advance = Math.Round(empSalary.Basic * salaryMaster.Deduction_Advance / 100, 0, MidpointRounding.AwayFromZero);
                            }
                            if (salaryMaster.Deduction_Bonus > 0)
                            {
                                empSalary.Scale_Deduction_Bonus = Math.Ceiling(empSalary.Scale_Basic * salaryMaster.Deduction_Bonus / 100);
                                empSalary.Deduction_Bonus = Math.Ceiling(empSalary.Basic * salaryMaster.Deduction_Bonus / 100);
                            }
                            if (salaryMaster.Deduction_Leave > 0)
                            {
                                empSalary.Scale_Deduction_Leave = Math.Round(empSalary.Scale_Basic * salaryMaster.Deduction_Leave / 100, 0, MidpointRounding.AwayFromZero);
                                empSalary.Deduction_Leave = Math.Round(empSalary.Basic * salaryMaster.Deduction_Leave / 100, 0, MidpointRounding.AwayFromZero);
                            }

                            //Non-Deduction of Leave and Bonus
                            empSalary.BonusInd = (bool)employee.BonusInd;
                            if (employee.BonusInd == false)
                            {
                                empSalary.Scale_Other_Allowance += empSalary.Scale_Deduction_Bonus;
                                empSalary.Other_Allowance += empSalary.Deduction_Bonus;
                            }
                            empSalary.LeaveInd = (bool)employee.LeaveInd;
                            if (employee.LeaveInd == false)
                            {
                                empSalary.Scale_Other_Allowance += empSalary.Scale_Deduction_Leave;
                                empSalary.Other_Allowance += empSalary.Deduction_Leave;
                            }

                            if (salaryMaster.SalType == "DO" || salaryMaster.SalType == "FIXED")
                            {
                                empSalary.Scale_Total_Earning = empSalary.Scale_Basic + empSalary.Scale_HRA + empSalary.Scale_Conv_Allow + empSalary.Scale_Weekly_Allow + empSalary.Scale_Spl_Allow + empSalary.Scale_Edu_Allow + empSalary.Scale_Earning_Advance + empSalary.Scale_Earning_Bonus + empSalary.Scale_Earning_Leave + empSalary.Scale_Other_Allowance;
                                empSalary.Total_Earning = empSalary.Basic + empSalary.HRA + empSalary.Conv_Allow + empSalary.Weekly_Allow + empSalary.Spl_Allow + empSalary.Edu_Allow + empSalary.Earning_Advance + empSalary.Earning_Bonus + empSalary.Earning_Leave + empSalary.Other_Allowance;

                            }
                            else if (salaryMaster.SalType == "WAGES")
                            {
                                empSalary.Scale_Total_Earning = empSalary.Scale_Basic + empSalary.Scale_Spl_Allow + empSalary.Scale_Weekly_Allow;
                                empSalary.Total_Earning = empSalary.Basic + empSalary.Spl_Allow + empSalary.Weekly_Allow;
                            }

                            if (employee.ESIInd == true)
                            {
                                if (salaryMaster.SalType == "WAGES")
                                {
                                    empSalary.Scale_ESIC_Employee = Math.Ceiling((empSalary.Scale_Total_Earning - empSalary.Scale_Other_Allowance) * salaryMaster.ESI_Perc_Employee / 100);
                                    empSalary.ESIC_Employee = Math.Ceiling((empSalary.Total_Earning - empSalary.Other_Allowance) * salaryMaster.ESI_Perc_Employee / 100);
                                    empSalary.Scale_ESIC_Employer = 0;
                                    empSalary.ESIC_Employer = 0;
                                }
                                else
                                {
                                    empSalary.Scale_ESIC_Employee = Math.Ceiling((empSalary.Scale_Total_Earning - empSalary.Scale_Other_Allowance) * salaryInfo.ESI_Perc_Employee / 100);
                                    empSalary.ESIC_Employee = Math.Ceiling((empSalary.Total_Earning - empSalary.Other_Allowance) * salaryInfo.ESI_Perc_Employee / 100);
                                    empSalary.Scale_ESIC_Employer = Math.Ceiling((empSalary.Scale_Total_Earning - empSalary.Scale_Other_Allowance) * salaryInfo.ESI_Perc_Employer / 100);
                                    empSalary.ESIC_Employer = Math.Ceiling((empSalary.Total_Earning - empSalary.Other_Allowance) * salaryInfo.ESI_Perc_Employer / 100);
                                }
                            }
                            else
                            {
                                empSalary.Scale_ESIC_Employee = 0;
                                empSalary.ESIC_Employee = 0;
                                empSalary.Scale_ESIC_Employer = 0;
                                empSalary.ESIC_Employer = 0;
                            }

                            if (salaryMaster.SalType == "DO" || salaryMaster.SalType == "WAGES" || salaryMaster.SalType == "FIXED")
                            {
                                empSalary.Scale_Total_Deduction = empSalary.Scale_PF_Employee + empSalary.Scale_PF_Employer + empSalary.Scale_ESIC_Employee + empSalary.Scale_ESIC_Employer + empSalary.Scale_TDS + empSalary.Scale_Deduction_Advance + empSalary.Scale_Deduction_Bonus + empSalary.Scale_Deduction_Leave;
                                empSalary.Total_Deduction = empSalary.PF_Employee + empSalary.PF_Employer + empSalary.ESIC_Employee + empSalary.ESIC_Employer + empSalary.TDS + empSalary.Deduction_Advance + empSalary.Deduction_Bonus + empSalary.Deduction_Leave;

                                //professional tax deduction calculation.

                                // Step 1: calculate CTC
                                decimal employeeCTC = Math.Round((decimal)employee.GrossSalary * 12, 2);

                                // If Professional Tax applicable
                                if (employee.IsProTaxDeductionApplied == true)
                                {
                                    var empStatCode = employee.StateCode == null ? "JH" : employee.StateCode;
                                    // Step 2: get PT master (state based)
                                    var ptMaster = _context.ProfessionalTaxMasters
                                                        .Include(x => x.Slabs)
                                                        .Where(x => x.StateCode == empStatCode && x.IsActive == true)
                                                        .FirstOrDefault();

                                    if (ptMaster != null)
                                    {
                                        // Step 3: Find correct slab
                                        var matchedSlab = ptMaster.Slabs
                                             .Where(s => s.IsActive == true &&
                                                         employeeCTC >= s.GrossSalaryFrom &&
                                                         employeeCTC <= s.GrossSalaryTo)
                                             .FirstOrDefault();

                                        if (matchedSlab != null)
                                        {
                                            // Step 4: Monthly tax calculation
                                            decimal monthlyPT = matchedSlab.MonthlyTaxAmount
                                                                 ?? Math.Round(matchedSlab.YearlyTaxAmount / 12, 2);

                                            // Step 5: Add to salary deduction
                                            empSalary.Total_Deduction += monthlyPT;
                                            empSalary.ProTax_Deduction = monthlyPT;

                                        }
                                    }
                                }

                                //Deduction_Calculation_End:


                                var GrossAmount = empSalary.Total_Earning - empSalary.Total_Deduction;
                                empSalary.GrossAmt = Math.Round(GrossAmount, 2);
                                empSalary.PaidAmt = Math.Round(GrossAmount, 0, MidpointRounding.AwayFromZero);
                                //empSalary.CTCMonth = Math.Round(empSalary.GrossAmt, 0, MidpointRounding.AwayFromZero);
                                //modified on 17Apr25 
                                empSalary.CTCMonth = Math.Round(empSalary.Total_Earning, 0, MidpointRounding.AwayFromZero);
                                SalaryAdjustment objadjustment = _context.SalaryAdjustments.Where(a => a.EmpId == EmpID && a.Month.ToLower() == Month.ToLower() && a.Year == Year && a.IsActive).FirstOrDefault();
                                if (objadjustment != null)
                                {
                                    empSalary.Adjustment = objadjustment.AdjustAmount;
                                    empSalary.AdjustmentType = objadjustment.AdjustType;
                                    empSalary.AdjustmentRemarks = objadjustment.Remarks;
                                    if (objadjustment.AdjustType == 1)
                                    {
                                        empSalary.PaidAmt += objadjustment.AdjustAmount;
                                        empSalary.CTCMonth += objadjustment.AdjustAmount;
                                    }
                                    else
                                    {
                                        empSalary.PaidAmt -= objadjustment.AdjustAmount;
                                        empSalary.CTCMonth -= objadjustment.AdjustAmount;
                                    }
                                }
                                else
                                {
                                    empSalary.Adjustment = 0;
                                    empSalary.AdjustmentType = 1;
                                }
                            }
                        }
                        empSalary.Scale_Total_Allowance = empSalary.Scale_HRA + empSalary.Scale_Conv_Allow + empSalary.Scale_Weekly_Allow + empSalary.Scale_Spl_Allow + empSalary.Scale_Edu_Allow + empSalary.Scale_Earning_Advance + empSalary.Scale_Earning_Bonus + empSalary.Scale_Earning_Leave;
                        empSalary.Total_Allowance = empSalary.HRA + empSalary.Conv_Allow + empSalary.Weekly_Allow + empSalary.Spl_Allow + empSalary.Edu_Allow + empSalary.Earning_Advance + empSalary.Earning_Bonus + empSalary.Earning_Leave;
                        empSalary.SalMonth = Month.ToUpper();
                        empSalary.SalYear = Year;
                        salaryInfo.Employee = employee;
                        salaryInfo.EmpSalary = empSalary;
                    }
                }
                return salaryInfo;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<SalarySlip> ProcessSalarySlip(int Id, string month, int year, string empCode)
        {
            SalarySlip salarySlip = new SalarySlip();

            var empSalary = await _context.EmployeeSalaries.Where(w => w.IsActive)
                            .FirstOrDefaultAsync(s => s.EmpCode == empCode && s.SalMonth == month && s.SalYear == year);
            if (empSalary != null)
            {
                salarySlip.Employee = await _context.Employees.FindAsync(empSalary.EmpId);
                salarySlip.Department = await _context.Departments.Where(d => d.Id == salarySlip.Employee.DeptId).FirstOrDefaultAsync();
                salarySlip.EmployeeSalary = empSalary;
                if (salarySlip.EmployeeSalary.SalType == "DO" || salarySlip.EmployeeSalary.SalType == "FIXED")
                {
                    // Remove Bonus Deducation Added in Other Allowances if Indicator is negative
                    if (!salarySlip.Employee.BonusInd == true && salarySlip.EmployeeSalary.Deduction_Bonus > 0)
                    {
                        salarySlip.EmployeeSalary.Scale_Other_Allowance -= salarySlip.EmployeeSalary.Scale_Deduction_Bonus;
                        salarySlip.EmployeeSalary.Other_Allowance -= salarySlip.EmployeeSalary.Deduction_Bonus;

                        salarySlip.EmployeeSalary.Scale_Total_Earning -= salarySlip.EmployeeSalary.Scale_Deduction_Bonus;
                        salarySlip.EmployeeSalary.Total_Earning -= salarySlip.EmployeeSalary.Deduction_Bonus;
                        salarySlip.EmployeeSalary.Scale_Total_Deduction -= salarySlip.EmployeeSalary.Scale_Deduction_Bonus;
                        salarySlip.EmployeeSalary.Total_Deduction -= salarySlip.EmployeeSalary.Deduction_Bonus;
                    }

                    // Remove Leave Deducation Added in Other Allowances if Indicator is negative
                    if (!salarySlip.Employee.LeaveInd == true && salarySlip.EmployeeSalary.Deduction_Leave > 0)
                    {
                        salarySlip.EmployeeSalary.Scale_Other_Allowance -= salarySlip.EmployeeSalary.Scale_Deduction_Leave;
                        salarySlip.EmployeeSalary.Other_Allowance -= salarySlip.EmployeeSalary.Deduction_Leave;

                        salarySlip.EmployeeSalary.Scale_Total_Earning -= salarySlip.EmployeeSalary.Scale_Deduction_Leave;
                        salarySlip.EmployeeSalary.Total_Earning -= salarySlip.EmployeeSalary.Deduction_Leave;
                        salarySlip.EmployeeSalary.Scale_Total_Deduction -= salarySlip.EmployeeSalary.Scale_Deduction_Leave;
                        salarySlip.EmployeeSalary.Total_Deduction -= salarySlip.EmployeeSalary.Deduction_Leave;
                    }
                }

                if (salarySlip.EmployeeSalary.AdjustmentType == -1)
                {
                    salarySlip.EmployeeSalary.Scale_Total_Deduction += salarySlip.EmployeeSalary.Adjustment;
                    salarySlip.EmployeeSalary.Total_Deduction += salarySlip.EmployeeSalary.Adjustment;
                }
                else if (salarySlip.EmployeeSalary.AdjustmentType == 1)
                {
                    salarySlip.EmployeeSalary.Scale_Other_Allowance += salarySlip.EmployeeSalary.Adjustment;
                    salarySlip.EmployeeSalary.Other_Allowance += salarySlip.EmployeeSalary.Adjustment;

                    salarySlip.EmployeeSalary.Scale_Total_Earning += salarySlip.EmployeeSalary.Adjustment;
                    salarySlip.EmployeeSalary.Total_Earning += salarySlip.EmployeeSalary.Adjustment;

                    salarySlip.EmployeeSalary.Scale_Amt += salarySlip.EmployeeSalary.Adjustment;
                }

                if (salarySlip.EmployeeSalary.Scale_Deduction_Advance <= 0)
                {
                    salarySlip.EmployeeSalary.Scale_Deduction_Advance = salarySlip.EmployeeSalary.Deduction_Advance;
                }

                if (salarySlip.Employee.BonusInd == true)
                {
                    if (salarySlip.EmployeeSalary.Scale_Deduction_Bonus <= 0)
                    {
                        salarySlip.EmployeeSalary.Scale_Deduction_Bonus = salarySlip.EmployeeSalary.Deduction_Bonus;
                    }
                }
                else
                {
                    salarySlip.EmployeeSalary.Scale_Deduction_Bonus = 0;
                    salarySlip.EmployeeSalary.Deduction_Bonus = 0;
                }

                if (salarySlip.Employee.LeaveInd == true)
                {
                    if (salarySlip.EmployeeSalary.Scale_Deduction_Leave <= 0)
                    {
                        salarySlip.EmployeeSalary.Scale_Deduction_Leave = salarySlip.EmployeeSalary.Deduction_Leave;
                    }
                }
                else
                {
                    salarySlip.EmployeeSalary.Scale_Deduction_Leave = 0;
                    salarySlip.EmployeeSalary.Deduction_Leave = 0;
                }

                salarySlip.EmployeeSalary.Scale_Amt = Math.Round(salarySlip.EmployeeSalary.Scale_Amt, 0, MidpointRounding.AwayFromZero);
                salarySlip.DeductionPFScale = Math.Round(salarySlip.EmployeeSalary.Scale_PF_Employee + salarySlip.EmployeeSalary.Scale_PF_Employer, 0, MidpointRounding.AwayFromZero);
                salarySlip.DeductionPF = Math.Round(salarySlip.EmployeeSalary.PF_Employee + salarySlip.EmployeeSalary.PF_Employer, 0, MidpointRounding.AwayFromZero);
                salarySlip.DeductionESICScale = Math.Round(salarySlip.EmployeeSalary.Scale_ESIC_Employee + salarySlip.EmployeeSalary.Scale_ESIC_Employer, 0, MidpointRounding.AwayFromZero);
                salarySlip.DeductionESIC = Math.Round(salarySlip.EmployeeSalary.ESIC_Employee + salarySlip.EmployeeSalary.ESIC_Employer, 0, MidpointRounding.AwayFromZero);
            }

            return salarySlip;
        }

        // 👇 Return tuple: bytes + filename
        public async Task<(byte[] FileBytes, string FileName)> ExportTxtFilesAsync(string Month = "", int Year = 0, int? deptId = 0)
        {
            Month = Month.ToUpper();
            string formatString = "0000.##";
            string filenameZip = $"OTHER BANK PAYMENT ({Month} {Year}).zip";
            byte[] databytes = Array.Empty<byte>();

            // Use async LINQ operations (EF Core)
            var BankTxtRecords = await _context.EmployeeSalaries
                .Join(_context.Employees, es => es.EmpId, e => e.Id, (es, e) => new { es, e })
                .Join(_context.EmployeeBankDetails, es_e => es_e.e.Id, eb => eb.EmpId, (es_e, eb) => new { es_e, eb })
                .Join(_context.Departments, es_e_eb => es_e_eb.es_e.e.DeptId, d => d.Id, (es_e_eb, d) => new { es_e_eb, d })
                .Join(_context.Companies, es_e_eb_d => es_e_eb_d.es_e_eb.es_e.e.CompanyId, c => c.CompanyId, (es_e_eb_d, c) => new { es_e_eb_d, c })
                .Where(w => w.es_e_eb_d.es_e_eb.es_e.es.SalMonth.ToUpper() == Month
                         && w.es_e_eb_d.es_e_eb.es_e.es.SalYear == Year
                         && w.es_e_eb_d.es_e_eb.es_e.e.IsActive == true
                         && w.es_e_eb_d.es_e_eb.es_e.es.IsActive == true
                         && w.es_e_eb_d.es_e_eb.eb.IsActive == true
                         && (deptId == 0 || w.es_e_eb_d.es_e_eb.es_e.e.DeptId == deptId)
                         )
                .Select(s => new SalaryExportForBank
                {
                    CompAcNo = s.c.BankAccountNo,
                    Amount = s.es_e_eb_d.es_e_eb.es_e.es.PaidAmt,
                    EmpAcNo = s.es_e_eb_d.es_e_eb.eb.ACNo,
                    EmpAccountType = "sb",
                    EmpBankName = s.es_e_eb_d.es_e_eb.eb.Bank,
                    EmpBankBranch = s.es_e_eb_d.es_e_eb.eb.Branch,
                    EmpIFSC = s.es_e_eb_d.es_e_eb.eb.IFSC,
                    EmpName = s.es_e_eb_d.es_e_eb.es_e.e.EmpName,
                    EmpDeptCode = s.es_e_eb_d.d.DeptCode,
                    EmpDeptName = s.es_e_eb_d.d.DeptName
                })
                .OrderBy(o => o.EmpName)
                .ToListAsync();

            if (BankTxtRecords.Any())
            {
                var Departments = BankTxtRecords
                    .Select(s => new { s.EmpDeptCode, s.EmpDeptName })
                    .Distinct()
                    .ToList();

                using var memoryStream = new MemoryStream();
                using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                {
                    var sbBOBAll = new StringBuilder();
                    var sbNonBOBAll = new StringBuilder();

                    string filenameBOBAll = $"ALL - BANK OF BARODA PAYMENT ({Month} {Year}).txt";
                    string filenameNonBOBAll = $"ALL - OTHER BANK PAYMENT ({Month} {Year}).txt";

                    var lstAllBOB = BankTxtRecords
                        .Where(b => b.EmpBankName.ToUpper() == "BANK OF BARODA")
                        .OrderBy(o => o.EmpName)
                        .ThenBy(o => o.EmpDeptName)
                        .ToList();

                    var lstAllNonBOB = BankTxtRecords
                        .Where(b => b.EmpBankName.ToUpper() != "BANK OF BARODA")
                        .OrderBy(o => o.EmpName)
                        .ThenBy(o => o.EmpDeptName)
                        .ToList();

                    // All-BOB Records
                    for (int i = 0; i < lstAllBOB.Count(); i++)
                    {
                        lstAllBOB[i].SNo = (i + 1).ToString(formatString);
                        sbBOBAll.AppendLine($"{lstAllBOB[i].SNo}|{lstAllBOB[i].CompAcNo}|{lstAllBOB[i].Amount:0.##}|{lstAllBOB[i].EmpIFSC}|{lstAllBOB[i].EmpAcNo}|{lstAllBOB[i].EmpName.ToUpper()}|{lstAllBOB[i].EmpAccountType}");
                    }

                    // All Non-BOB Records
                    for (int i = 0; i < lstAllNonBOB.Count(); i++)
                    {
                        lstAllNonBOB[i].SNo = (i + 1).ToString(formatString);
                        sbNonBOBAll.AppendLine($"{lstAllNonBOB[i].SNo}|{lstAllNonBOB[i].CompAcNo}|{lstAllNonBOB[i].Amount:0.##}|{lstAllNonBOB[i].EmpIFSC}|{lstAllNonBOB[i].EmpAcNo}|{lstAllNonBOB[i].EmpName.ToUpper()}|{lstAllNonBOB[i].EmpAccountType}");
                    }

                    // Per Department Files
                    foreach (var dept in Departments)
                    {
                        string fileBOB = $"{dept.EmpDeptName.ToUpper()} - BANK OF BARODA PAYMENT ({Month} {Year}).txt";
                        string fileNonBOB = $"{dept.EmpDeptName.ToUpper()} - OTHER BANK PAYMENT ({Month} {Year}).txt";

                        var lstBOB = lstAllBOB.Where(b => b.EmpDeptCode == dept.EmpDeptCode).OrderBy(o => o.EmpName).ToList();
                        var lstNonBOB = lstAllNonBOB.Where(b => b.EmpDeptCode == dept.EmpDeptCode).OrderBy(o => o.EmpName).ToList();

                        var sbBOB = new StringBuilder();
                        var sbNonBOB = new StringBuilder();

                        for (int i = 0; i < lstBOB.Count(); i++)
                        {
                            lstBOB[i].SNo = (i + 1).ToString(formatString);
                            sbBOB.AppendLine($"{lstBOB[i].SNo}|{lstBOB[i].CompAcNo}|{lstBOB[i].Amount:0.##}|{lstBOB[i].EmpIFSC}|{lstBOB[i].EmpAcNo}|{lstBOB[i].EmpName.ToUpper()}|{lstBOB[i].EmpAccountType}");
                        }

                        for (int i = 0; i < lstNonBOB.Count(); i++)
                        {
                            lstNonBOB[i].SNo = (i + 1).ToString(formatString);
                            sbNonBOB.AppendLine($"{lstNonBOB[i].SNo}|{lstNonBOB[i].CompAcNo}|{lstNonBOB[i].Amount:0.##}|{lstNonBOB[i].EmpIFSC}|{lstNonBOB[i].EmpAcNo}|{lstNonBOB[i].EmpName.ToUpper()}|{lstNonBOB[i].EmpAccountType}");
                        }

                        var entryBOB = archive.CreateEntry(fileBOB);
                        await using (var writer = new StreamWriter(entryBOB.Open()))
                            await writer.WriteAsync(sbBOB.ToString());

                        var entryNonBOB = archive.CreateEntry(fileNonBOB);
                        await using (var writer = new StreamWriter(entryNonBOB.Open()))
                            await writer.WriteAsync(sbNonBOB.ToString());
                    }

                    // Add combined ALL files
                    var entryAllBOB = archive.CreateEntry(filenameBOBAll);
                    await using (var writer = new StreamWriter(entryAllBOB.Open()))
                        await writer.WriteAsync(sbBOBAll.ToString());

                    var entryAllNonBOB = archive.CreateEntry(filenameNonBOBAll);
                    await using (var writer = new StreamWriter(entryAllNonBOB.Open()))
                        await writer.WriteAsync(sbNonBOBAll.ToString());
                }

                databytes = memoryStream.ToArray();
            }

            return (databytes, filenameZip);
        }

        public async Task<byte[]> ExportSalariesToExcelAsync(string Month, int Year, int? deptId = 0)
        {
            Month = Month.ToUpper();
            byte[] databytes = new byte[] { };

            var lstSalaryExportForBank = await _context.EmployeeSalaries
                .Join(_context.Employees, es => es.EmpId, e => e.Id, (es, e) => new { es, e })
                .Join(_context.EmployeeBankDetails, es_e => es_e.e.Id, eb => eb.EmpId, (es_e, eb) => new { es_e, eb })
                .Join(_context.Departments, es_e_eb => es_e_eb.es_e.e.DeptId, d => d.Id, (es_e_eb, d) => new { es_e_eb, d })
                .Join(_context.Companies, es_e_eb_d => es_e_eb_d.es_e_eb.es_e.e.CompanyId, c => c.CompanyId, (es_e_eb_d, c) => new { es_e_eb_d, c })
                .Where(w =>
                    w.es_e_eb_d.es_e_eb.es_e.es.SalMonth.ToUpper() == Month &&
                    w.es_e_eb_d.es_e_eb.es_e.es.SalYear == Year &&
                    w.es_e_eb_d.es_e_eb.es_e.e.IsActive == true &&
                    w.es_e_eb_d.es_e_eb.es_e.es.IsActive == true &&
                    w.es_e_eb_d.es_e_eb.eb.IsActive == true
                    && (deptId == 0 || w.es_e_eb_d.es_e_eb.es_e.e.DeptId == deptId)
                    )
                .Select(s => new SalaryExportForBank
                {
                    Amount = s.es_e_eb_d.es_e_eb.es_e.es.PaidAmt,
                    EmpAcNo = s.es_e_eb_d.es_e_eb.eb.ACNo,
                    EmpBankName = s.es_e_eb_d.es_e_eb.eb.Bank,
                    EmpBankBranch = s.es_e_eb_d.es_e_eb.eb.Branch,
                    EmpIFSC = s.es_e_eb_d.es_e_eb.eb.IFSC,
                    EmpCode = s.es_e_eb_d.es_e_eb.es_e.e.EmpCode,
                    EmpName = s.es_e_eb_d.es_e_eb.es_e.e.EmpName.Trim(),
                    EmpDeptCode = s.es_e_eb_d.d.DeptCode,
                    EmpDeptName = s.es_e_eb_d.d.DeptName
                })
                .OrderBy(o => o.EmpDeptName)
                .ThenBy(o => o.EmpName)
                .ToListAsync();

            if (lstSalaryExportForBank.Any())
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add($"{Month} {Year}");
                    worksheet.Cell("A1").Value = "S. No.";
                    worksheet.Cell("B1").Value = "Emp Code";
                    worksheet.Cell("C1").Value = "Emp Name";
                    worksheet.Cell("D1").Value = "Department";
                    worksheet.Cell("E1").Value = "Bank Account Number";
                    worksheet.Cell("F1").Value = "Branch";
                    worksheet.Cell("G1").Value = "IFSC";
                    worksheet.Cell("H1").Value = "Amount";

                    var rngHeaders = worksheet.Range("A1:H1");
                    rngHeaders.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                    rngHeaders.Style.Font.Bold = true;
                    rngHeaders.Style.Fill.BackgroundColor = XLColor.Gray;

                    for (int i = 0; i < lstSalaryExportForBank.Count; i++)
                    {
                        int rowIndex = i + 2;
                        var item = lstSalaryExportForBank[i];

                        worksheet.Cell(rowIndex, 1).Value = i + 1;
                        worksheet.Cell(rowIndex, 2).Value = item.EmpCode;
                        worksheet.Cell(rowIndex, 3).Value = item.EmpName;
                        worksheet.Cell(rowIndex, 4).Value = item.EmpDeptName;
                        worksheet.Cell(rowIndex, 5).SetValue(item.EmpAcNo);
                        worksheet.Cell(rowIndex, 6).Value = item.EmpBankBranch;
                        worksheet.Cell(rowIndex, 7).Value = item.EmpIFSC;
                        worksheet.Cell(rowIndex, 8).Value = item.Amount;
                        worksheet.Cell(rowIndex, 8).Style.NumberFormat.Format = "#";
                    }

                    worksheet.Columns(1, 8).AdjustToContents();

                    using (MemoryStream outputStream = new MemoryStream())
                    {
                        workbook.SaveAs(outputStream);
                        databytes = outputStream.ToArray();
                    }
                }
            }

            return databytes;
        }



        // Main method to generate PDFs
        public async Task<SalaryPdfResult> ExportSalariesToPdfAsync(string Month, int Year, int? deptId = 0, string checkNoBob = "", string checkNoOther = "", string firstAccNo = "", string secondAccNo = "")
        {
            Month = Month.ToUpper();
            SalaryPdfResult result = new SalaryPdfResult();

            // Fetch salary data
            var lstSalaryExportForBank = await _context.EmployeeSalaries
                .Join(_context.Employees, es => es.EmpId, e => e.Id, (es, e) => new { es, e })
                .Join(_context.EmployeeBankDetails, x => x.e.Id, eb => eb.EmpId, (x, eb) => new { x, eb })
                .Where(w =>
                    w.x.es.SalMonth.ToUpper() == Month &&
                    w.x.es.SalYear == Year &&
                    w.x.e.IsActive == true &&
                    w.x.es.IsActive == true &&
                    w.eb.IsActive == true &&
                    (deptId == 0 || w.x.e.DeptId == deptId)
                )
                .Select(s => new SalaryExportForBank
                {
                    Amount = s.x.es.PaidAmt,
                    EmpAcNo = s.eb.ACNo,
                    EmpBankBranch = s.eb.Branch,
                    EmpBankName = s.eb.Bank,
                    EmpIFSC = s.eb.IFSC,
                    EmpCode = s.x.e.EmpCode,
                    EmpName = s.x.e.EmpName.Trim()
                })
                .OrderBy(o => o.EmpName)
                .ToListAsync();

            if (!lstSalaryExportForBank.Any())
                return result;

            // Split by Bank
            var bobList = lstSalaryExportForBank
                            .Where(x => x.EmpBankName.ToUpper().Contains("BARODA"))
                            .ToList();

            var otherBanksList = lstSalaryExportForBank
                            .Where(x => !x.EmpBankName.ToUpper().Contains("BARODA"))
                            .ToList();

            // Generate PDFs
            result.BankOfBarodaPdf = GeneratePdf("Bank of Baroda", bobList, Month, Year, checkNoBob, firstAccNo);
            result.OtherBanksPdf = GeneratePdf("Other Banks", otherBanksList, Month, Year, checkNoOther, secondAccNo);

            return result;
        }


        public class PdfHeaderFooter : PdfPageEventHelper
        {
            public Image Logo { get; set; }
            public BaseColor FooterBg { get; set; }
            public Font FooterFont { get; set; }

            // Bigger + bold page number font
            private Font PageNumberFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, BaseColor.WHITE);

            public override void OnEndPage(PdfWriter writer, Document document)
            {
                // ================= HEADER =================
                PdfPTable header = new PdfPTable(2);
                header.TotalWidth = document.PageSize.Width - document.LeftMargin - document.RightMargin;
                header.SetWidths(new float[] { 80, 20 });

                // empty left cell
                header.AddCell(new PdfPCell(new Phrase(""))
                {
                    Border = Rectangle.NO_BORDER
                });

                // logo right
                header.AddCell(new PdfPCell(Logo)
                {
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    PaddingBottom = 10
                });

                header.WriteSelectedRows(
                    0, -1,
                    document.LeftMargin,
                    document.PageSize.Height - 10,
                    writer.DirectContent);

                // ================= FOOTER =================
                PdfPTable footer = new PdfPTable(2);
                footer.TotalWidth = document.PageSize.Width - document.LeftMargin - document.RightMargin;
                footer.SetWidths(new float[] { 80, 20 });  // left: address text, right: page number

                // Footer Address (Center)
                PdfPCell footerText = new PdfPCell(new Phrase(
                    "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur\n" +
                    "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
                    FooterFont))
                {
                    BackgroundColor = FooterBg,
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_CENTER,
                    Padding = 5
                };
                // footer.AddCell(footerText);

                // Page Number (Right Side, Big & Bold)
                PdfPCell pageNumberCell = new PdfPCell(new Phrase(
                     " " + writer.PageNumber, PageNumberFont))
                {
                    BackgroundColor = FooterBg,
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    Padding = 5
                };
                // footer.AddCell(pageNumberCell);

                // Footer placed safely above the bottom margin
                footer.WriteSelectedRows(
                    0, -1,
                    document.LeftMargin,
                    document.BottomMargin + 15,   // <-- Extra margin to avoid overlap
                    writer.DirectContent);
            }
        }

        private byte[] GeneratePdf(string bankName, List<SalaryExportForBank> list, string Month, int Year, string checkNo, string accNo)
        {
            if (!list.Any()) return null;

            decimal totalAmount = list.Sum(x => x.Amount);
            int totalEmployees = list.Count;

            using (MemoryStream ms = new MemoryStream())
            {
                Document document = new Document(PageSize.A4, 40f, 40f, 55f, 45f);
                PdfWriter writer = PdfWriter.GetInstance(document, ms);

                // === LOGO ===
                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
                Image logo = Image.GetInstance(logoPath);
                logo.ScaleAbsolute(105f, 35f);

                // === FOOTER ===
                BaseColor primary = new BaseColor(14, 116, 144);
                Font footerFont = FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE);

                writer.PageEvent = new PdfHeaderFooter
                {
                    Logo = logo,
                    FooterFont = footerFont,
                    FooterBg = primary
                };

                document.Open();

                // === FONTS ===
                Font bold16 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
                Font bold12 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12);
                Font bold11 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11);
                Font normal11 = FontFactory.GetFont(FontFactory.HELVETICA, 11);
                Font bold10 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);

                // DATE & PLACE
                Paragraph datePlace = new Paragraph($"Date: {DateTime.Now:dd-MM-yyyy}\nPlace: Jamshedpur\n", normal11)
                {
                    Alignment = Element.ALIGN_RIGHT
                };
                document.Add(datePlace);

                // BANK DETAILS
                document.Add(new Paragraph($"To,\nThe Bank Manager,\n{bankName}\nTisco Branch\n", normal11));
                document.Add(new Paragraph($"Subject: Salary Statement for {Month} {Year}\n", bold16));
                //document.Add(new Paragraph($"Cheque No: {checkNo}\n", bold12));

                // MAIN BODY
                Paragraph intro = new Paragraph("", normal11);

                intro.Add("Dear Sir/Madam,\n");
                intro.Add("Please transfer the below given amount to their respective bank accounts.\n\n");

                intro.Add(new Phrase("Total Amount: ", bold11));
                intro.Add(new Phrase($"Rs. {totalAmount:F2}\n", normal11));

                // === Cheque No + Account No together ===
                intro.Add(new Phrase("Cheque No: ", bold11));
                intro.Add(new Phrase($"{checkNo}   ", normal11));

                intro.Add(new Phrase("Account No: ", bold11));
                intro.Add(new Phrase($"{accNo}\n\n", normal11));

                intro.Add("Payment details for Tisco / Jusco / Other Bank are listed below.");

                intro.SpacingAfter = 2f;

                document.Add(intro);

                // TABLE
                PdfPTable table = new PdfPTable(7)
                {
                    WidthPercentage = 100,
                    SpacingBefore = 2f,
                    SpacingAfter = 10f,
                    KeepTogether = false
                };

                table.SetWidths(new float[] { 3f, 5f, 10f, 11f, 8f, 8f, 7f });

                string[] headers = { "S.No", "Emp Code", "Emp Name", "Bank Account", "Branch", "IFSC", "Amount" };

                foreach (var h in headers)
                {
                    PdfPCell header = new PdfPCell(new Phrase(h, bold10))
                    {
                        BackgroundColor = BaseColor.LIGHT_GRAY,
                        Padding = 5,
                        HorizontalAlignment = Element.ALIGN_CENTER
                    };
                    table.AddCell(header);
                }

                Font rowFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

                for (int i = 0; i < list.Count; i++)
                {
                    var item = list[i];

                    table.AddCell(new PdfPCell(new Phrase((i + 1).ToString(), rowFont)) { Padding = 5 });
                    table.AddCell(new PdfPCell(new Phrase(item.EmpCode, rowFont)) { Padding = 5 });
                    table.AddCell(new PdfPCell(new Phrase(item.EmpName, rowFont)) { Padding = 5 });
                    table.AddCell(new PdfPCell(new Phrase(item.EmpAcNo, rowFont)) { Padding = 5 });
                    table.AddCell(new PdfPCell(new Phrase(item.EmpBankBranch, rowFont)) { Padding = 5 });
                    table.AddCell(new PdfPCell(new Phrase(item.EmpIFSC, rowFont)) { Padding = 5 });

                    PdfPCell amt = new PdfPCell(new Phrase(item.Amount.ToString("F2"), rowFont))
                    {
                        Padding = 5,
                        HorizontalAlignment = Element.ALIGN_RIGHT
                    };
                    table.AddCell(amt);
                }

                // TOTAL ROW
                PdfPCell totalText = new PdfPCell(new Phrase("TOTAL", bold10))
                {
                    Colspan = 6,
                    Padding = 6,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    BackgroundColor = new BaseColor(230, 230, 230)
                };
                table.AddCell(totalText);

                PdfPCell totalVal = new PdfPCell(new Phrase(totalAmount.ToString("F2"), bold10))
                {
                    Padding = 6,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    BackgroundColor = new BaseColor(230, 230, 230)
                };
                table.AddCell(totalVal);

                document.Add(table);

                // SIGNATURE + AMOUNT IN WORDS
                Paragraph footer = new Paragraph("", normal11);

                footer.Add($"Total Employees: {totalEmployees}\n\n");

                // ⭐ AMOUNT IN WORDS (Bold)
                footer.Add(new Phrase("Amount in Words: ", normal11));
                footer.Add(new Phrase($"{NumberToWordsIndian(totalAmount)} Only\n\n", bold11));

                footer.Add("Thank you.\n\nYours faithfully,\n\n____________________________\n");
                footer.Add("Authorized Signatory\nLivelihood Systems\n");
                document.Add(footer);


                document.Close();
                return ms.ToArray();
            }
        }
        public static string NumberToWordsIndian(decimal number)
        {
            if (number == 0)
                return "Zero Rupees";

            long rupees = (long)Math.Floor(number);
            int paise = (int)((number - rupees) * 100);

            return $"{ConvertNumberToWords(rupees)} Rupees" +
                   (paise > 0 ? $" and {ConvertNumberToWords(paise)} Paise" : "");
        }

        private static string ConvertNumberToWords(long number)
        {
            if (number == 0)
                return "Zero";

            string[] units = { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine" };
            string[] teens = { "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen" };
            string[] tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };

            string words = "";

            if ((number / 10000000) > 0)
            {
                words += ConvertNumberToWords(number / 10000000) + " Crore ";
                number %= 10000000;
            }

            if ((number / 100000) > 0)
            {
                words += ConvertNumberToWords(number / 100000) + " Lakh ";
                number %= 100000;
            }

            if ((number / 1000) > 0)
            {
                words += ConvertNumberToWords(number / 1000) + " Thousand ";
                number %= 1000;
            }

            if ((number / 100) > 0)
            {
                words += ConvertNumberToWords(number / 100) + " Hundred ";
                number %= 100;
            }

            if (number > 0)
            {
                if (number < 10)
                    words += units[number];
                else if (number < 20)
                    words += teens[number - 10];
                else
                {
                    words += tens[number / 10];
                    if ((number % 10) > 0)
                        words += " " + units[number % 10];
                }
            }

            return words.Trim();
        }


        //private byte[] GeneratePdf(string bankName, List<SalaryExportForBank> list, string Month, int Year, string checkNo, string accNo)
        //{
        //    if (!list.Any()) return null;

        //    decimal totalAmount = list.Sum(x => x.Amount);
        //    int totalEmployees = list.Count;

        //    using (MemoryStream ms = new MemoryStream())
        //    {
        //        // Slightly reduced top margin so content starts earlier
        //        Document document = new Document(PageSize.A4, 40f, 40f, 55f, 45f);
        //        PdfWriter writer = PdfWriter.GetInstance(document, ms);

        //        // === LOGO ===
        //        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
        //        Image logo = Image.GetInstance(logoPath);
        //        logo.ScaleAbsolute(105f, 35f);

        //        // === FOOTER ===
        //        BaseColor primary = new BaseColor(14, 116, 144);
        //        Font footerFont = FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE);

        //        writer.PageEvent = new PdfHeaderFooter
        //        {
        //            Logo = logo,
        //            FooterFont = footerFont,
        //            FooterBg = primary
        //        };

        //        document.Open();

        //        // === FONTS ===
        //        Font bold16 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
        //        Font bold12 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12);
        //        Font bold11 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11);
        //        Font normal11 = FontFactory.GetFont(FontFactory.HELVETICA, 11);
        //        Font bold10 = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);

        //        // =====================================================
        //        // DATE & PLACE (RIGHT ALIGNED)
        //        // =====================================================
        //        Paragraph datePlace = new Paragraph($"Date: {DateTime.Now:dd-MM-yyyy}\nPlace: Jamshedpur\n", normal11)
        //        {
        //            Alignment = Element.ALIGN_RIGHT
        //        };
        //        document.Add(datePlace);

        //        // =====================================================
        //        // BANK DETAILS
        //        // =====================================================
        //        document.Add(new Paragraph($"To,\nThe Bank Manager,\n{bankName}\nTisco Branch\n", normal11));
        //        document.Add(new Paragraph($"Subject: Salary Statement for {Month} {Year}\n", bold16));
        //        document.Add(new Paragraph($"Cheque No: {checkNo}\n", bold12));

        //        // =====================================================
        //        // MAIN TEXT (VERY CLEAN SPACING)
        //        // =====================================================
        //        Paragraph intro = new Paragraph("", normal11);

        //        intro.Add("Dear Sir/Madam,\n");
        //        intro.Add("Please find below the list of employees whose salary is to be credited to their respective bank accounts.\n\n");

        //        intro.Add(new Phrase("Total Amount: ", bold11));
        //        intro.Add(new Phrase($"Rs. {totalAmount:F2}\n", normal11));

        //        intro.Add(new Phrase("Account No: ", bold11));
        //        intro.Add(new Phrase($"{accNo}\n\n", normal11));

        //        intro.Add("Payment details for Tisco / Jusco / Other Bank are listed below.");
        //        intro.SpacingAfter = 2f;   // <<< KEY FIX: very small spacing

        //        document.Add(intro);

        //        // =====================================================
        //        // TABLE – WILL NOT JUMP PAGE NOW
        //        // =====================================================
        //        PdfPTable table = new PdfPTable(7)
        //        {
        //            WidthPercentage = 100,
        //            SpacingBefore = 2f,
        //            SpacingAfter = 10f,

        //            KeepTogether = false  // <<< MAIN FIX: allows table to start immediately
        //        };

        //        table.SetWidths(new float[] { 3f, 5f, 10f, 11f, 8f, 8f, 7f });

        //        string[] headers = { "S.No", "Emp Code", "Emp Name", "Bank Account", "Branch", "IFSC", "Amount" };

        //        foreach (var h in headers)
        //        {
        //            PdfPCell header = new PdfPCell(new Phrase(h, bold10))
        //            {
        //                BackgroundColor = BaseColor.LIGHT_GRAY,
        //                Padding = 5,
        //                HorizontalAlignment = Element.ALIGN_CENTER
        //            };
        //            table.AddCell(header);
        //        }

        //        Font rowFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

        //        for (int i = 0; i < list.Count; i++)
        //        {
        //            var item = list[i];

        //            table.AddCell(new PdfPCell(new Phrase((i + 1).ToString(), rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpCode, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpName, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpAcNo, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpBankBranch, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpIFSC, rowFont)) { Padding = 5 });

        //            PdfPCell amt = new PdfPCell(new Phrase(item.Amount.ToString("F2"), rowFont))
        //            {
        //                Padding = 5,
        //                HorizontalAlignment = Element.ALIGN_RIGHT
        //            };
        //            table.AddCell(amt);
        //        }

        //        // TOTAL ROW
        //        PdfPCell totalText = new PdfPCell(new Phrase("TOTAL", bold10))
        //        {
        //            Colspan = 6,
        //            Padding = 6,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            BackgroundColor = new BaseColor(230, 230, 230)
        //        };
        //        table.AddCell(totalText);

        //        PdfPCell totalVal = new PdfPCell(new Phrase(totalAmount.ToString("F2"), bold10))
        //        {
        //            Padding = 6,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            BackgroundColor = new BaseColor(230, 230, 230)
        //        };
        //        table.AddCell(totalVal);

        //        document.Add(table);

        //        // =====================================================
        //        // SIGNATURE — CLOSER TO TABLE
        //        // =====================================================
        //        Paragraph footer = new Paragraph("", normal11);
        //        footer.Add($"Total Employees: {totalEmployees}\n\n");
        //        footer.Add("Thank you.\n\nYours faithfully,\n\n____________________________\n");
        //        footer.Add("Authorized Signatory\nLivelihood Systems\n");
        //        document.Add(footer);

        //        document.Close();
        //        return ms.ToArray();
        //    }
        //}





        //private byte[] GeneratePdf(string bankName, List<SalaryExportForBank> list, string Month, int Year, string checkNo, string accNo)
        //{
        //    if (!list.Any()) return null;

        //    decimal totalAmount = list.Sum(x => x.Amount);
        //    int totalEmployees = list.Count;

        //    using (MemoryStream ms = new MemoryStream())
        //    {
        //        Document document = new Document(PageSize.A4, 40f, 40f, 80f, 50f);
        //        PdfWriter writer = PdfWriter.GetInstance(document, ms);

        //        // === LOAD LOGO ===
        //        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
        //        Image logo = Image.GetInstance(logoPath);
        //        logo.ScaleAbsolute(105f, 35f);

        //        // === FOOTER ===
        //        BaseColor primary = new BaseColor(14, 116, 144);
        //        Font footerFont = FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE);

        //        writer.PageEvent = new PdfHeaderFooter
        //        {
        //            Logo = logo,
        //            FooterFont = footerFont,
        //            FooterBg = primary
        //        };

        //        document.Open();

        //        Font headingFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
        //        Font normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 11);
        //        Font headingFontCheck = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11);
        //        document.Add(new Paragraph(
        //              $"Date: {DateTime.Now:dd-MM-yyyy}\nPlace: Jamshedpur\n",
        //              normalFont
        //          ));

        //        document.Add(new Paragraph($"To,\nThe Bank Manager,\n{bankName}\nTisco Branch\n\n", normalFont));          
        //        document.Add(new Paragraph($"Subject: Salary Statement for {Month} {Year}\n\n", headingFont));
        //        document.Add(new Paragraph($"Cheque No: {checkNo}\n\n", headingFontCheck));

        //        // 🔹 FIXED PARAGRAPH WITH TOTAL + ACCOUNT NO
        //        document.Add(new Paragraph(
        //            $"Dear Sir/Madam,\n\n" +
        //            $"Please find below the list of employees whose salary is to be credited into their respective bank accounts.\n" +
        //            $"The Cheque No - {checkNo} amounting to Rs. {totalAmount:F2} is enclosed.\n" +
        //            $"A/c No - {accNo} for Tisco/Jusco/Other Bank Bonus payment as per details below.\n\n",
        //            normalFont));

        //        // === TABLE START ===
        //        PdfPTable table = new PdfPTable(7) { WidthPercentage = 100 };
        //        table.SetWidths(new float[] { 3f, 5f, 10f, 11f, 8f, 8f, 7f });

        //        Font headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
        //        string[] headers = { "S.No", "Emp Code", "Emp Name", "Bank Account", "Branch", "IFSC", "Amount" };

        //        foreach (var h in headers)
        //        {
        //            table.AddCell(new PdfPCell(new Phrase(h, headerFont))
        //            {
        //                BackgroundColor = BaseColor.LIGHT_GRAY,
        //                Padding = 5
        //            });
        //        }

        //        Font rowFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

        //        for (int i = 0; i < list.Count; i++)
        //        {
        //            var item = list[i];

        //            table.AddCell(new PdfPCell(new Phrase((i + 1).ToString(), rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpCode, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpName, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpAcNo, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpBankBranch, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpIFSC, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.Amount.ToString("F2"), rowFont))
        //            {
        //                Padding = 5,
        //                HorizontalAlignment = Element.ALIGN_RIGHT
        //            });
        //        }

        //        // ⭐⭐⭐ ADD TOTAL ROW AT BOTTOM ⭐⭐⭐
        //        Font totalFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);

        //        PdfPCell totalCell = new PdfPCell(new Phrase("TOTAL", totalFont))
        //        {
        //            Colspan = 6,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            Padding = 6,
        //            BackgroundColor = new BaseColor(230, 230, 230)
        //        };
        //        table.AddCell(totalCell);

        //        PdfPCell totalValCell = new PdfPCell(new Phrase(totalAmount.ToString("F2"), totalFont))
        //        {
        //            Padding = 6,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            BackgroundColor = new BaseColor(230, 230, 230)
        //        };
        //        table.AddCell(totalValCell);

        //        document.Add(table);

        //        // FOOTER PARAGRAPH
        //        document.Add(new Paragraph(
        //            $"\nTotal Employees: {totalEmployees}\n\n" +
        //            "Thank you.\n\nYours faithfully,\n\n____________________________\n" +
        //            "Authorized Signatory\nLivelihood Systems\n\n" , normalFont));

        //        document.Close();
        //        return ms.ToArray();
        //    }
        //}


        //private byte[] GeneratePdf(string bankName, List<SalaryExportForBank> list, string Month, int Year, string checkNo ,string accNo)
        //{
        //    if (!list.Any()) return null;

        //    using (MemoryStream ms = new MemoryStream())
        //    {
        //        Document document = new Document(PageSize.A4, 40f, 40f, 80f, 50f);
        //        // top margin increased for header, bottom for footer

        //        PdfWriter writer = PdfWriter.GetInstance(document, ms);

        //        // === LOAD LOGO ===
        //        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
        //        Image logo = Image.GetInstance(logoPath);
        //        logo.ScaleAbsolute(105f, 35f);

        //        // === FOOTER COLORS ===
        //        BaseColor primary = new BaseColor(14, 116, 144);
        //        Font footerFont = FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE);

        //        // === ATTACH HEADER/FOOTER EVENT ===
        //        writer.PageEvent = new PdfHeaderFooter
        //        {
        //            Logo = logo,
        //            FooterFont = footerFont,
        //            FooterBg = primary
        //        };

        //        document.Open();

        //        // === CONTENT STARTS HERE (Header/Footer auto added) ===

        //        Font headingFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
        //        Font normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 11);
        //        Font headingFontCheck = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11);

        //        document.Add(new Paragraph($"To,\nThe Bank Manager,\n{bankName}\nTisco Branch\n\n", normalFont));
        //        document.Add(new Paragraph($"Subject: Salary Statement for {Month} {Year}\n\n", headingFont));
        //        document.Add(new Paragraph($"Cheque No: {checkNo}\n\n", headingFontCheck));
        //        //i want totalmaount and toatl amount clumn below also at final when table ends,

        //        document.Add(new Paragraph(
        //            $"Dear Sir/Madam,\n\nPlease find below the list of employees whose salary "
        //            + "should be credited to their respective bank accounts. The Cheque No - {}\n\n ,Amount : {TotalAmount} is  attcahed with it ,A/c No - {accNo} for Tisco ,jusco ,Other Bank Bonus payment as per below.", normalFont));

        //        // TABLE
        //        PdfPTable table = new PdfPTable(7) { WidthPercentage = 100 };
        //        table.SetWidths(new float[] { 3f, 5f, 10f, 11f, 8f, 8f, 7f });

        //        Font headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
        //        string[] headers = { "S.No", "Emp Code", "Emp Name", "Bank Account", "Branch", "IFSC", "Amount" };

        //        foreach (var h in headers)
        //            table.AddCell(new PdfPCell(new Phrase(h, headerFont))
        //            { BackgroundColor = BaseColor.LIGHT_GRAY, Padding = 5 });

        //        Font rowFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

        //        for (int i = 0; i < list.Count; i++)
        //        {
        //            var item = list[i];
        //            table.AddCell(new PdfPCell(new Phrase((i + 1).ToString(), rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpCode, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpName, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpAcNo, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpBankBranch, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.EmpIFSC, rowFont)) { Padding = 5 });
        //            table.AddCell(new PdfPCell(new Phrase(item.Amount.ToString("F2"), rowFont)) { Padding = 5, HorizontalAlignment = Element.ALIGN_RIGHT });
        //        }

        //        document.Add(table);

        //        document.Add(new Paragraph(
        //            "\n\nThank you.\n\nYours faithfully,\n\n____________________________\n" +
        //            "Authorized Signatory\nLivelihood Systems\n\n" +
        //            $"Date: {DateTime.Now:dd-MM-yyyy}\nPlace: Jamshedpur\n", normalFont));

        //        document.Close();
        //        return ms.ToArray();
        //    }
        //}


        public decimal Calc_Weekly_Allowance(decimal Qty = 1.0M)
        {
            decimal value;
            if (Qty <= 0.22M)
            {
                value = 0;
            }
            else if (Qty > 0.22M && Qty < 0.44M)
            {
                value = 1.4M;
            }
            else if (Qty > 0.44M && Qty < 0.66M)
            {
                value = 1.4M * 2;
            }
            else if (Qty > 0.66M && Qty < 1.0M)
            {
                value = 1.4M * 3;
            }
            else
            {
                value = 5.6M;
            }
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        #region Salary processed view and Master

        public async Task<ApiResult<List<EmployeeAttendanceDTO>>> GetEmployeeMonthlyAttendanceAsync(int? DeptId, string month, int year)
        {
            var apiResult = new ApiResult<List<EmployeeAttendanceDTO>>();
            var userID = _appUserService.UserId;

            // Step 1: Get employees whose salary is already processed for this month/year
            var processedEmpCodes = await _context.EmployeeSalaries
                .Where(s => s.SalMonth == month && s.SalYear == year)
                .Select(s => s.EmpCode)
                .Distinct()
                .ToListAsync();

            // Step 2: Base query
            var queryBase = _context.EmployeeAttendances
                .Join(_context.Employees, A => A.EmpCode, E => E.EmpCode, (A, E) => new { A, E })
                .Join(_context.Departments, A_E => A_E.E.DeptId, D => D.Id, (A_E, D) => new { A_E, D })
                .Where(w =>
                    w.A_E.A.IsActive == true &&
                    w.A_E.A.Year == year &&
                    w.A_E.A.Month == month &&
                    w.A_E.E.IsActive == true &&
                    !processedEmpCodes.Contains(w.A_E.A.EmpCode) // exclude already processed salary rows
                );

            // Step 3: Conditionally apply department filter only if DeptId is valid
            if (DeptId.HasValue && DeptId.Value > 0)
            {
                queryBase = queryBase.Where(w => w.D.Id == DeptId.Value);
            }

            // Step 4: Project to DTO
            var query = await queryBase
                .Select(s => new EmployeeAttendanceDTO()
                {
                    Id = s.A_E.A.Id,
                    EmpName = s.A_E.E.EmpName,
                    EmpId = s.A_E.E.Id,
                    EmpCode = s.A_E.A.EmpCode,
                    Month = s.A_E.A.Month,
                    Year = s.A_E.A.Year,
                    PrsDays = s.A_E.A.PrsDays,
                    AbsDays = s.A_E.A.AbsDays,
                    OffDays = s.A_E.A.OffDays,
                    WorkDays = s.A_E.A.WorkDays,
                    CreatedBy = s.A_E.A.CreatedBy,
                    CreatedDate = s.A_E.A.CreatedDate,
                    UpdatedBy = s.A_E.A.UpdatedBy,
                    UpdatedDate = s.A_E.A.UpdatedDate,
                    IsActive = s.A_E.A.IsActive,
                })
                .ToListAsync();

            // Step 5: Return result
            apiResult.IsSuccessful = query.Any();
            apiResult.Message = query.Any() ? "Success" : "No data found";
            apiResult.Data = query;

            return apiResult;
        }


        public async Task<ApiResult<List<SalaryViewModel>>> ViewSalaryAsync(int? deptId, string month, int year)
        {
            var apiResult = new ApiResult<List<SalaryViewModel>>();
            var resultList = new List<SalaryViewModel>();

            // Prepare ViewModel
            var vModel = new SalaryViewModel
            {
                DepartmentId = deptId ?? 0,
                ListSalaryInfo = new List<SalaryInfo>(),
                //SelectListDepartments = App.SelectListDepartments(deptId),
                SelectListMonths = App.SelectListMonths(month ?? DateTime.Now.ToString("MMMM")),
                SelectListYears = App.SelectListFinYrs(year.ToString())
            };

            vModel.iMonth = !string.IsNullOrEmpty(month)
                ? DateTime.ParseExact(month, "MMMM", CultureInfo.CurrentCulture).Month
                : DateTime.Now.Month;

            vModel.iYear = year;

            if (!string.IsNullOrEmpty(month) && year > 0)
            {
                var query = _context.EmployeeSalaries
                    .Join(_context.Employees,
                        es => es.EmpId,
                        e => e.Id,
                        (es, e) => new { es, e })
                    .Where(a => a.es.IsActive == true && a.e.IsActive == true &&
                                a.es.SalMonth.ToLower() == month.ToLower() &&
                                a.es.SalYear == year);

                if (vModel.DepartmentId > 0)
                    query = query.Where(w => w.e.DeptId == vModel.DepartmentId);

                var empSalaries = await query.Select(s => s.es).ToListAsync();

                foreach (var empSalary in empSalaries)
                {
                    var employee = await _context.Employees.FindAsync(empSalary.EmpId);
                    if (employee != null)
                    {
                        vModel.ListSalaryInfo.Add(new SalaryInfo
                        {
                            Employee = employee,
                            EmpSalary = empSalary
                        });
                    }
                }
            }

            resultList.Add(vModel);

            apiResult.IsSuccessful = vModel.ListSalaryInfo.Any();
            apiResult.Message = vModel.ListSalaryInfo.Any() ? "Success" : "No data found";
            apiResult.Data = resultList;

            return apiResult;
        }



        public async Task<ApiResult<SalaryDashboardResponse>> GetSalaryDashboardAsync(SalaryDashboardFilters filter)
        {
            var apiResult = new ApiResult<SalaryDashboardResponse>();

            int fromMonth, fromYear, toMonth, toYear;

            #region Salary Period Resolution

            if (filter.ThisMonth)
            {
                var now = DateTime.Now;
                fromMonth = toMonth = now.Month;
                fromYear = toYear = now.Year;
            }
            else if (filter.LastMonth)
            {
                var last = DateTime.Now.AddMonths(-1);
                fromMonth = toMonth = last.Month;
                fromYear = toYear = last.Year;
            }
            else if (filter.FinancialYear)
            {
                var now = DateTime.Now;
                fromYear = now.Month >= 4 ? now.Year : now.Year - 1;
                fromMonth = 4;
                toMonth = 3;
                toYear = fromYear + 1;
            }
            else if (!string.IsNullOrEmpty(filter.FromMonth)
               && !string.IsNullOrEmpty(filter.ToMonth)
               && filter.FromYear.HasValue
               && filter.ToYear.HasValue)
            {
                // 🔹 Parse numeric months instead of month names
                fromMonth = int.Parse(filter.FromMonth);
                toMonth = int.Parse(filter.ToMonth);
                fromYear = filter.FromYear.Value;
                toYear = filter.ToYear.Value;
            }
            else
            {
                apiResult.IsSuccessful = false;
                apiResult.Message = "Invalid salary period filter";
                return apiResult;
            }

            #endregion

            // 🔹 Base Query: Filter by YEAR only in SQLs
            var baseQuery = _context.EmployeeSalaries
                .Join(_context.Employees, es => es.EmpId, e => e.Id, (es, e) => new { es, e })
                .Join(_context.Departments, ee => ee.e.DeptId, d => d.Id, (ee, d) => new { ee.es, ee.e, d })
                .Where(x => x.es.IsActive == true && x.e.IsActive == true && x.d.IsActive == true);

            if (filter.DepartmentId.HasValue && filter.DepartmentId > 0)
                baseQuery = baseQuery.Where(x => x.e.DeptId == filter.DepartmentId);

            if (filter.EmpId.HasValue && filter.EmpId > 0)
                baseQuery = baseQuery.Where(x => x.e.Id == filter.EmpId);

            // 🔹 Filter by year only in SQL to reduce dataset
            baseQuery = baseQuery.Where(x =>
                (x.es.SalYear >= fromYear && x.es.SalYear <= toYear));

            // 🔹 Fetch into memory for month filtering (EF cannot parse string month)
            var data = await baseQuery.ToListAsync();

            // 🔹 Month Filtering in memory
            data = data.Where(x =>
            {
                int monthNo = GetMonthNumber(x.es.SalMonth);
                int year = x.es.SalYear;

                bool afterStart = year > fromYear || (year == fromYear && monthNo >= fromMonth);
                bool beforeEnd = year < toYear || (year == toYear && monthNo <= toMonth);

                return afterStart && beforeEnd;
            }).ToList();

            // 🔹 Summary
            var summary = new SalaryDashboardSummary
            {
                TotalGrossSalary = data.Sum(x => x.es.GrossAmt),
                TotalNetSalary = data.Sum(x => x.es.PaidAmt),
                TotalPFEmployee = data.Sum(x => x.es.PF_Employee),
                TotalPFEmployer = data.Sum(x => x.es.PF_Employer),
                TotalESICEmployee = data.Sum(x => x.es.ESIC_Employee),
                TotalESICEmployer = data.Sum(x => x.es.ESIC_Employer),
                TotalTDS = data.Sum(x => x.es.TDS),
                TotalProfessionalTax = data.Sum(x => x.es.ProTax_Deduction ?? 0),
                TotalDeductions = data.Sum(x => x.es.Total_Deduction)
            };

            // 🔹 Pagination
            int totalRecords = data.Count;
            int skip = (filter.PageNumber - 1) * filter.PageSize;
            var pagedData = data
                .OrderBy(x => x.e.EmpCode)
                .Skip(skip)
                .Take(filter.PageSize)
                .Select(x => new SalaryDashboardRow
                {
                    EmpId = x.e.Id,
                    EmpCode = x.e.EmpCode,
                    EmployeeName = x.e.EmpName,
                    SalMonth = x.es.SalMonth,
                    SalYear = x.es.SalYear,
                    GrossSalary = x.es.GrossAmt,
                    NetSalary = x.es.PaidAmt,
                    PFEmployee = x.es.PF_Employee,
                    PFEmployer = x.es.PF_Employer,
                    ESICEmployee = x.es.ESIC_Employee,
                    ESICEmployer = x.es.ESIC_Employer,
                    TDS = x.es.TDS,
                    ProfessionalTax = x.es.ProTax_Deduction ?? 0
                }).ToList();

            apiResult.IsSuccessful = pagedData.Any();
            apiResult.Message = pagedData.Any() ? "Success" : "No data found";
            apiResult.Data = new SalaryDashboardResponse
            {
                Summary = summary,
                Details = pagedData,
                TotalRecords = totalRecords,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };

            return apiResult;
        }




        private static int GetMonthNumber(string monthName)
        {
            return DateTime.ParseExact(
                monthName,
                "MMMM",
                CultureInfo.InvariantCulture
            ).Month;
        }



        public async Task<ApiResult<PagedResult<SalaryInfo>>> ViewSalaryPagedAsync(
    int? deptId, string month, int year, int pageNumber, int pageSize,
    string? searchEmpName, string? searchEmpCode, string? searchDesignation)
        {
            var apiResult = new ApiResult<PagedResult<SalaryInfo>>();
            var query = _context.EmployeeSalaries
                .Join(_context.Employees,
                      es => es.EmpId,
                      e => e.Id,
                      (es, e) => new { es, e })
                .Where(a => a.es.IsActive == true && a.e.IsActive == true &&
                            a.es.SalMonth.ToLower() == month.ToLower() &&
                            a.es.SalYear == year);

            if (deptId > 0)
                query = query.Where(w => w.e.DeptId == deptId);

            // 🔍 Apply search filters
            if (!string.IsNullOrEmpty(searchEmpName))
                query = query.Where(w => w.e.EmpName.Contains(searchEmpName));
            if (!string.IsNullOrEmpty(searchEmpCode))
                query = query.Where(w => w.e.EmpCode.Contains(searchEmpCode));
            if (!string.IsNullOrEmpty(searchDesignation))
                query = query.Where(w => w.e.Designation.Contains(searchDesignation));

            var totalRecords = await query.CountAsync();

            var data = await query
                .OrderBy(w => w.e.EmpName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new SalaryInfo
                {
                    Employee = s.e,
                    EmpSalary = s.es
                })
                .ToListAsync();

            apiResult.Data = new PagedResult<SalaryInfo>
            {
                Items = data,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalRecords = totalRecords
            };

            apiResult.IsSuccessful = apiResult.Data.Items.Count() > 0 ? true : false;
            apiResult.Message = apiResult.IsSuccessful == true ? "Success" : "No Data found.";
            return apiResult;
        }



        public async Task<ApiResult> DeleteProcessedSalary(List<EmployeeProcessedSalaryDTO> salaryProcessedModels)
        {
            var result = new ApiResult();

            if (salaryProcessedModels == null || !salaryProcessedModels.Any())
            {
                result.IsSuccessful = false;
                result.Message = "No salary data provided.";
                return result;
            }

            int deletedCount = 0;

            try
            {
                foreach (var model in salaryProcessedModels)
                {
                    if (model.EmpId > 0)
                    {
                        // Find the processed salary record
                        var processedSalaryData = await _context.EmployeeSalaries
                            .Where(w => w.IsActive
                                        && w.EmpId == model.EmpId
                                        && w.EmpCode == model.EmpCode
                                        && w.SalMonth == model.SalMonth
                                        && w.SalYear == model.SalYear
                                        && w.Id == model.Id)
                            .FirstOrDefaultAsync();

                        if (processedSalaryData != null)
                        {
                            // Option 1: Remove from database
                            _context.EmployeeSalaries.Remove(processedSalaryData);

                            // Option 2: Soft delete
                            //processedSalaryData.IsActive = false;
                            //processedSalaryData.UpdatedDate = DateTime.Now;

                            //also deactive special allwonce provided for that entries.

                            //var specialAllowances = await _context.SalarySpecialAllowances
                            //    .Where(sa => sa.IsActive
                            //                 && sa.EmpCode == model.EmpCode
                            //                 && sa.EmpId == model.EmpId
                            //                 && sa.Month == model.SalMonth
                            //                 && sa.Year == model.SalYear)
                            //    .ToListAsync();

                            //foreach (var allowance in specialAllowances)
                            //{
                            //    allowance.IsActive = false;
                            //    allowance.UpdatedDate = DateTime.Now;
                            //    allowance.UpdatedBy = _appUserService.UserId;
                            //    allowance.Remarks = $"Deactivated due to salary record deletion for {model.SalMonth} {model.SalYear}.";
                            //}
                            deletedCount++;
                        }
                    }
                }

                if (deletedCount > 0)
                {
                    int res = await _context.SaveChangesAsync();
                    if (res > 0)
                    {
                        result.IsSuccessful = true;
                        result.Message = $"{res} salary record(s) deleted successfully.";
                    }
                    else
                    {
                        result.IsSuccessful = false;
                        result.Message = $"{deletedCount} salary record(s) not deleted .";
                    }
                }
                else
                {
                    result.IsSuccessful = false;
                    result.Message = "No matching salary records found to delete.";
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.Message = "Failed to delete salary records. " + ex.Message;
            }

            return result;
        }


        public async Task<object> GetHRMasterMappingAsync(
              int? tenantId, int? clientId, int? companyId, int? empId,
              int pageNumber, int pageSize,
              string? sortColumn, string? sortDirection)
        {
            var data = new List<Dictionary<string, object>>();

            using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            using var cmd = new SqlCommand("Get_HRMasterFullMapping", conn);

            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@TenantId", tenantId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@ClientId", clientId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@CompanyId", companyId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@EmpId", empId ?? (object)DBNull.Value);

            await conn.OpenAsync();
            var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }
                data.Add(row);
            }

            // Sorting
            if (!string.IsNullOrEmpty(sortColumn) && data.Count > 0 && data[0].ContainsKey(sortColumn))
            {
                data = sortDirection?.ToLower() == "desc"
                    ? data.OrderByDescending(x => x[sortColumn]).ToList()
                    : data.OrderBy(x => x[sortColumn]).ToList();
            }

            // Pagination
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Max(pageSize, 1);

            return new
            {
                totalRecords = data.Count,
                data = data.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList()
            };
        }

        #endregion


        #region Excel Download

        public byte[] GenerateSalaryDashboardExcel(SalaryDashboardFilters filter)
        {
            // Use the same logic as GetSalaryDashboardAsync to get filtered data
            var data = _context.EmployeeSalaries
                .Join(_context.Employees, es => es.EmpId, e => e.Id, (es, e) => new { es, e })
                .Join(_context.Departments, ee => ee.e.DeptId, d => d.Id, (ee, d) => new { ee.es, ee.e, d })
                .Where(x => x.es.IsActive == true && x.e.IsActive == true && x.d.IsActive);

            if (filter.DepartmentId.HasValue && filter.DepartmentId > 0)
                data = data.Where(x => x.e.DeptId == filter.DepartmentId);

            if (filter.EmpId.HasValue && filter.EmpId > 0)
                data = data.Where(x => x.e.Id == filter.EmpId);

            // Salary Period Resolution
            int fromMonth, toMonth, fromYear, toYear;
            ResolveSalaryPeriod(filter, out fromMonth, out toMonth, out fromYear, out toYear);

            var filteredData = data
                .ToList() // fetch into memory for month filtering
                .Where(x => {
                    int monthNo = GetMonthNumber(x.es.SalMonth);
                    int year = x.es.SalYear;
                    return (year > fromYear || (year == fromYear && monthNo >= fromMonth))
                        && (year < toYear || (year == toYear && monthNo <= toMonth));
                })
                .OrderBy(x => x.e.EmpCode)
                .ToList();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("SalaryDashboard");


            // Define headers based on EmployeeSalary fields
            string[] headers = {
            "EmpId","Emp Code","Employee Name","Month","Year","Salary Type","Scale Basic","Basic",
            "Scale DA","DA","Scale HRA","HRA","Scale Conv Allow","Conv Allow","Scale Weekly Allow",
            "Weekly Allow","Scale Spl Allow","Spl Allow","Scale Edu Allow","Edu Allow","Scale Earning Bonus",
            "Earning Bonus","Scale Earning Leave","Earning Leave","Scale Earning Advance","Earning Advance",
            "Scale Other Allowance","Other Allowance","Scale PF Employer","PF Employer","Scale PF Employee",
            "PF Employee","Scale ESIC Employer","ESIC Employer","Scale ESIC Employee","ESIC Employee",
            "Leave Ind","Bonus Ind","Scale TDS","TDS","Scale Deduction Advance","Deduction Advance",
            "Scale Deduction Bonus","Deduction Bonus","Scale Deduction Leave","Deduction Leave","Do No","Do Rate",
            "Perc","Qty","Scale Amt","Amt","Rate","Scale Total Deduction","Total Deduction","Professional Tax",
            "Scale Total Allowance","Total Allowance","Scale Total Earning","Total Earning","Gross Amount",
            "Adjustment Type","Adjustment","Adjustment Remarks","Paid Amount","Present Days","Work Days",
            "CTC Month","Bank Name","Bank Branch","Bank AC No","Bank IFSC","Created Date","Updated Date","Is Active"
        };

            // Add headers to worksheet
            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
                worksheet.Column(i + 1).AdjustToContents();
            }

            // Fill data
            for (int i = 0; i < filteredData.Count; i++)
            {
                var row = filteredData[i];
                int col = 1;

                worksheet.Cell(i + 2, col++).Value = row.e.Id;
                worksheet.Cell(i + 2, col++).Value = row.es.EmpCode;
                worksheet.Cell(i + 2, col++).Value = row.e.EmpName;
                worksheet.Cell(i + 2, col++).Value = row.es.SalMonth;
                worksheet.Cell(i + 2, col++).Value = row.es.SalYear;
                worksheet.Cell(i + 2, col++).Value = row.es.SalType;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Basic;
                worksheet.Cell(i + 2, col++).Value = row.es.Basic;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_DA;
                worksheet.Cell(i + 2, col++).Value = row.es.DA;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_HRA;
                worksheet.Cell(i + 2, col++).Value = row.es.HRA;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Conv_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Conv_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Weekly_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Weekly_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Spl_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Spl_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Edu_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Edu_Allow;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Earning_Bonus;
                worksheet.Cell(i + 2, col++).Value = row.es.Earning_Bonus;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Earning_Leave;
                worksheet.Cell(i + 2, col++).Value = row.es.Earning_Leave;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Earning_Advance;
                worksheet.Cell(i + 2, col++).Value = row.es.Earning_Advance;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Other_Allowance;
                worksheet.Cell(i + 2, col++).Value = row.es.Other_Allowance;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_PF_Employer;
                worksheet.Cell(i + 2, col++).Value = row.es.PF_Employer;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_PF_Employee;
                worksheet.Cell(i + 2, col++).Value = row.es.PF_Employee;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_ESIC_Employer;
                worksheet.Cell(i + 2, col++).Value = row.es.ESIC_Employer;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_ESIC_Employee;
                worksheet.Cell(i + 2, col++).Value = row.es.ESIC_Employee;
                worksheet.Cell(i + 2, col++).Value = row.es.LeaveInd;
                worksheet.Cell(i + 2, col++).Value = row.es.BonusInd;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_TDS;
                worksheet.Cell(i + 2, col++).Value = row.es.TDS;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Deduction_Advance;
                worksheet.Cell(i + 2, col++).Value = row.es.Deduction_Advance;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Deduction_Bonus;
                worksheet.Cell(i + 2, col++).Value = row.es.Deduction_Bonus;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Deduction_Leave;
                worksheet.Cell(i + 2, col++).Value = row.es.Deduction_Leave;
                worksheet.Cell(i + 2, col++).Value = row.es.DoNo;
                worksheet.Cell(i + 2, col++).Value = row.es.DoRate;
                worksheet.Cell(i + 2, col++).Value = row.es.Perc;
                worksheet.Cell(i + 2, col++).Value = row.es.Qty;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Amt;
                worksheet.Cell(i + 2, col++).Value = row.es.Amt;
                worksheet.Cell(i + 2, col++).Value = row.es.Rate;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Total_Deduction;
                worksheet.Cell(i + 2, col++).Value = row.es.Total_Deduction;
                worksheet.Cell(i + 2, col++).Value = row.es.ProTax_Deduction ?? 0;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Total_Allowance;
                worksheet.Cell(i + 2, col++).Value = row.es.Total_Allowance;
                worksheet.Cell(i + 2, col++).Value = row.es.Scale_Total_Earning;
                worksheet.Cell(i + 2, col++).Value = row.es.Total_Earning;
                worksheet.Cell(i + 2, col++).Value = row.es.GrossAmt;
                worksheet.Cell(i + 2, col++).Value = row.es.AdjustmentType;
                worksheet.Cell(i + 2, col++).Value = row.es.Adjustment;
                worksheet.Cell(i + 2, col++).Value = row.es.AdjustmentRemarks;
                worksheet.Cell(i + 2, col++).Value = row.es.PaidAmt;
                worksheet.Cell(i + 2, col++).Value = row.es.PrsDay;
                worksheet.Cell(i + 2, col++).Value = row.es.WorkDays;
                worksheet.Cell(i + 2, col++).Value = row.es.CTCMonth;
                worksheet.Cell(i + 2, col++).Value = row.es.BankName;
                worksheet.Cell(i + 2, col++).Value = row.es.BankBranch;
                worksheet.Cell(i + 2, col++).Value = row.es.BankACNo;
                worksheet.Cell(i + 2, col++).Value = row.es.BankIFSC;
                worksheet.Cell(i + 2, col++).Value = row.es.CreatedDate;
                worksheet.Cell(i + 2, col++).Value = row.es.UpdatedDate;
                worksheet.Cell(i + 2, col++).Value = row.es.IsActive;
            }
           
            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            return ms.ToArray();
        }

        // Helper to resolve salary period
        private void ResolveSalaryPeriod(SalaryDashboardFilters filter, out int fromMonth, out int toMonth, out int fromYear, out int toYear)
        {
            if (filter.ThisMonth)
            {
                var now = DateTime.Now;
                fromMonth = toMonth = now.Month;
                fromYear = toYear = now.Year;
            }
            else if (filter.LastMonth)
            {
                var last = DateTime.Now.AddMonths(-1);
                fromMonth = toMonth = last.Month;
                fromYear = toYear = last.Year;
            }
            else if (filter.FinancialYear)
            {
                var now = DateTime.Now;
                fromYear = now.Month >= 4 ? now.Year : now.Year - 1;
                fromMonth = 4;
                toMonth = 3;
                toYear = fromYear + 1;
            }
            else if (!string.IsNullOrEmpty(filter.FromMonth) && !string.IsNullOrEmpty(filter.ToMonth)
                && filter.FromYear.HasValue && filter.ToYear.HasValue)
            {
                fromMonth = int.Parse(filter.FromMonth);
                toMonth = int.Parse(filter.ToMonth);
                fromYear = filter.FromYear.Value;
                toYear = filter.ToYear.Value;
            }
            else
            {
                fromMonth = toMonth = fromYear = toYear = 0;
            }
        }


        #endregion



    }
}
