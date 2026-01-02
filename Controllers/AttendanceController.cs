using iTextSharp.text;
using iTextSharp.text.pdf;
using LHS_WEB_API.Data;
using LHS_WEB_API.Helper.EmailTemplates;
using LHS_WEB_API.Helper.PdfTempltes.Templates;
using LHS_WEB_API.Interface;
using LHS_WEB_API.InterfaceServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly ISalaryProcessService _salaryProcessService;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IEmailService _emailService;
        private readonly PdfService _pdfService;
        private readonly ILogger<EmployeeService> _logger;
        private readonly ICurrentUserService _appUserService;
        public AttendanceController(IAttendanceService service, ApplicationDbContext context, IWebHostEnvironment env , ISalaryProcessService salaryProcessService, IEmailService emailService, PdfService pdfService, ILogger<EmployeeService> logger, ICurrentUserService appUserService)
        {
            _service = service;
            _context = context;
            _env = env;
            _salaryProcessService = salaryProcessService;
            _emailService = emailService;
            _pdfService = pdfService;
            _logger = logger;
            _appUserService = appUserService;
        }


        [HttpPost("GetEmployeeMonthlyAttendacne")]
        public async Task<ActionResult<List<EmployeeAttendanceDTO>>> GetEmployeeMonthlyAttendacne([FromBody] MonthlyAttendanceRequest request)
        {
            var data = await _service.GetEmployeeMonthlyAttendanceAsync(request.DeptId, request.Month,request.Year);
            //if (data == null || !data.Data.Any())
            //    return NotFound();
            return Ok(data);
        }


        [HttpGet("ExportEmployeeAttendancePdf")]
        public async Task<IActionResult> ExportEmployeeAttendancePdf(string empCode, string month, int year)
        {
            try
            {
                var data = await _service.GetEmployeeAttendanceReportAsync(empCode, month, year);
                if (data == null || data.AttendanceDays == null || !data.AttendanceDays.Any())
                    return NotFound("No data found for the given employee and month.");

                // Normalize attendance dates
                var normalizedDays = data.AttendanceDays
                    .Select(d => { d.AttendanceDate = d.AttendanceDate.ToLocalTime().Date; return d; })
                    .ToList();

                var dayMap = normalizedDays
                    .GroupBy(d => d.AttendanceDate)
                    .Select(g => g.First())
                    .ToDictionary(d => d.AttendanceDate, d => d);

                int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
                int daysInMonth = DateTime.DaysInMonth(year, monthNumber);

                decimal totalWorkingDays = data.TotalWorkingDays;
                decimal totalPresent = data.TotalPresent;
                decimal totalLeave = data.TotalLeave;
                decimal totalAbsent = data.TotalAbsent;
                decimal totalOff = data.TotalOff;

                using (var ms = new MemoryStream())
                {
                    var doc = new Document(PageSize.A4, 35f, 35f, 40f, 60f);
                    PdfWriter.GetInstance(doc, ms);
                    doc.Open();

                    // === COLORS & FONTS ===
                    BaseColor primary = new BaseColor(14, 116, 144);
                    BaseColor lightGray = new BaseColor(240, 240, 240);
                    BaseColor white = BaseColor.WHITE;

                    var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f, BaseColor.BLACK);
                    var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f, BaseColor.BLACK);
                    var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 9f, BaseColor.BLACK);
                    var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f, white);

                    // === HEADER (Blue Banner with Logo) ===
                    var header = new PdfPTable(2) { WidthPercentage = 100 };
                    header.SetWidths(new float[] { 20, 80 });

                    string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
                    Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
                    if (logo != null) logo.ScaleAbsolute(105f, 30f);

                    header.AddCell(logo != null
                        ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT }
                        : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });
                    
                    header.AddCell(new PdfPCell(new Phrase($"LIVELIHOOD SYSTEMS\n Attendance Report - {data.Month} {data.Year}", headFont))
                    {
                        Border = Rectangle.NO_BORDER,
                        BackgroundColor = primary,
                        HorizontalAlignment = Element.ALIGN_RIGHT,
                        Padding = 6f
                    });

                    doc.Add(header);

                    // === REPORT TITLE ===
                    //var title = new Paragraph($"Attendance Report - {data.Month} {data.Year}", titleFont)
                    //{
                    //    Alignment = Element.ALIGN_CENTER,
                    //    SpacingAfter = 8f
                    //};
                    //doc.Add(title);

                    // === EMPLOYEE INFO ===
                    PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingAfter = 8f };
                    empTable.SetWidths(new float[] { 25, 25, 25, 25 });

                    void AddEmpCell(string text, bool isHeader = false)
                    {
                        empTable.AddCell(new PdfPCell(new Phrase(text, isHeader ? labelFont : textFont))
                        {
                            BackgroundColor = isHeader ? lightGray : white,
                            HorizontalAlignment = Element.ALIGN_LEFT,
                            Padding = 4f,
                            BorderColor = BaseColor.GRAY
                        });
                    }

                    AddEmpCell("Employee Name", true); AddEmpCell("Employee Code", true);
                    AddEmpCell("Department", true); AddEmpCell("Month & Year", true);
                    AddEmpCell(data.EmpName); AddEmpCell(data.EmpCode);
                    AddEmpCell(data.Department); AddEmpCell($"{data.Month} {data.Year}");
                    doc.Add(empTable);

                    // === ATTENDANCE TABLE ===
                    var attTable = new PdfPTable(7)
                    {
                        WidthPercentage = 100,
                        HeaderRows = 1,
                        SpacingAfter = 10f
                    };
                    attTable.SetWidths(new float[] { 5, 13, 13, 10, 10, 10, 25 });

                    var fontHead = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8.5f, BaseColor.WHITE);
                    string[] headers = { "S.No", "Date", "Status", "Shift", "In Time", "Out Time", "Remarks" };
                    foreach (var h in headers)
                    {
                        attTable.AddCell(new PdfPCell(new Phrase(h, fontHead))
                        {
                            BackgroundColor = primary,
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            Padding = 3.5f,
                            BorderColor = BaseColor.GRAY
                        });
                    }

                    var fontTable = FontFactory.GetFont(FontFactory.HELVETICA, 8.5f);
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        var date = new DateTime(year, monthNumber, day).Date;
                        dayMap.TryGetValue(date, out var d);
                        float pad = 3f;

                        attTable.AddCell(new PdfPCell(new Phrase(day.ToString(), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(date.ToString("dd-MMM"), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Status ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Shift ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.InTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.OutTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Remarks ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_LEFT });
                    }

                    doc.Add(attTable);

                    // === SUMMARY (Compact 2-row format) ===
                    var summaryItems = new List<(string Label, string Value)>
                        {
                            ("Working Days", totalWorkingDays.ToString()),
                            ("Present", totalPresent.ToString()),
                            ("Absent", totalAbsent.ToString()),
                            ("Leave", totalLeave.ToString()),
                            ("Off", totalOff.ToString())
                        };

                    PdfPTable summaryTable = new PdfPTable(summaryItems.Count)
                    {
                        WidthPercentage = 100,
                        SpacingBefore = 6f,
                        SpacingAfter = 6f
                    };

                    foreach (var item in summaryItems)
                    {
                        summaryTable.AddCell(new PdfPCell(new Phrase(item.Label, labelFont))
                        {
                            BackgroundColor = lightGray,
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            BorderColor = BaseColor.GRAY,
                            Padding = 4f
                        });
                    }
                    foreach (var item in summaryItems)
                    {
                        summaryTable.AddCell(new PdfPCell(new Phrase(item.Value, textFont))
                        {
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            BorderColor = BaseColor.GRAY,
                            Padding = 4f
                        });
                    }
                    doc.Add(summaryTable);

                    // === DECLARATION + SIGNATURE ===
                    var fontDecl = FontFactory.GetFont(FontFactory.HELVETICA, 9f);
                    doc.Add(new Paragraph("I hereby declare that the above attendance record is true to the best of my knowledge.\n\n", fontDecl)
                    { Alignment = Element.ALIGN_LEFT });

                    var signTable = new PdfPTable(2) { WidthPercentage = 100 };
                    signTable.SetWidths(new float[] { 50, 50 });
                    var fontSign = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 9f);

                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nEmployee Signature", fontSign))
                    { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT });
                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nAuthorized Signatory", fontSign))
                    { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });
                    doc.Add(signTable);

                    // === FOOTER ===
                    PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 6f };
                    footer.AddCell(new PdfPCell(new Phrase(
                        "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
                        "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
                        FontFactory.GetFont(FontFactory.HELVETICA, 7, white)))
                    {
                        BackgroundColor = primary,
                        Border = Rectangle.NO_BORDER,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 4f
                    });
                    doc.Add(footer);

                    // === CLOSE ===
                    doc.Close();
                    var fileName = $"{data.EmpCode}_{data.Month}_{data.Year}_Attendance.pdf";
                    return File(ms.ToArray(), "application/pdf", fileName);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }






        //[HttpGet("ExportSalarySlipPdf")]
        //public async Task<IActionResult> ExportSalarySlipPdf(string empCode, string month, int year)
        //{
        //    try
        //    {
        //        // 🔹 Fetch Employee
        //        var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode == empCode);
        //        if (emp == null) return NotFound("Employee not found.");

        //        // 🔹 Fetch Processed Salary Slip
        //        var sal = await _salaryProcessService.ProcessSalarySlip(emp.Id, month, year, empCode);
        //        if (sal == null || sal.EmployeeSalary == null)
        //            return NotFound($"Salary record not found for {month} {year}.");

        //        var es = sal.EmployeeSalary;

        //        // 🔹 Department Name
        //        var deptName = await _context.Departments
        //            .Where(d => d.Id == emp.DeptId)
        //            .Select(d => d.DeptName)
        //            .FirstOrDefaultAsync() ?? "-";

        //        // 🔹 Leave Summary
        //        var leaveTxn = await _context.EmployeeLeaveTransactions
        //            .Where(l => l.EmpCode == empCode && l.IsActive)
        //            .OrderByDescending(l => l.CreatedDate)
        //            .FirstOrDefaultAsync();

        //        decimal remainingPaid = leaveTxn?.RemainingPaidLeave ?? 0;
        //        decimal remainingCasual = leaveTxn?.RemainingCasualLeave ?? 0;
        //        decimal remainingFestival = leaveTxn?.RemainingFestivalLeave ?? 0;

        //        // 🔹 Attendance
        //        int monthNum = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
        //        var attendance = await _context.EmployeeAttendanceDaily
        //            .Where(a => a.EmpCode == empCode && a.AttendanceDate.Month == monthNum && a.AttendanceDate.Year == year && a.IsActive)
        //            .ToListAsync();

        //        int present = attendance.Count(a => a.AttendanceStatus == "Present");
        //        int absent = attendance.Count(a => a.AttendanceStatus == "Absent");
        //        int leave = attendance.Count(a => a.AttendanceStatus.Contains("Leave"));
        //        int off = attendance.Count(a => a.AttendanceStatus.Contains("Off"));
        //        int nh = attendance.Count(a => a.AttendanceStatus.Contains("NH/A")) +
        //                 attendance.Count(a => a.AttendanceStatus.Contains("NH/P"));

        //        // === PDF GENERATION ===
        //        using var ms = new MemoryStream();
        //        var doc = new Document(PageSize.A5.Rotate(), 20f, 20f, 25f, 25f);
        //        PdfWriter.GetInstance(doc, ms);
        //        doc.Open();

        //        BaseColor primary = new BaseColor(14, 116, 144);
        //        BaseColor lightGray = new BaseColor(240, 240, 240);
        //        BaseColor white = BaseColor.WHITE;

        //        var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, white);
        //        var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.BLACK);
        //        var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);

        //        // === HEADER ===
        //        var header = new PdfPTable(2) { WidthPercentage = 100 };
        //        header.SetWidths(new float[] { 20, 80 });

        //        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
        //        Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
        //        if (logo != null) logo.ScaleAbsolute(105f, 35f);

        //        header.AddCell(logo != null
        //            ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER }
        //            : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

        //        header.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS\nSalary Slip", headFont))
        //        {
        //            Border = Rectangle.NO_BORDER,
        //            BackgroundColor = primary,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            Padding = 6f
        //        });

        //        doc.Add(header);

        //        // ======================================
        //        //        EMPLOYEE DETAILS 4 COLUMN
        //        // ======================================
        //        PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f };
        //        empTable.SetWidths(new float[] { 25, 25, 25, 25 });

        //        void AddCell(string txt, bool isHeader = false)
        //        {
        //            empTable.AddCell(new PdfPCell(new Phrase(txt, isHeader ? headFont : textFont))
        //            {
        //                BackgroundColor = isHeader ? primary : white,
        //                BorderColor = BaseColor.GRAY,
        //                Padding = 3f
        //            });
        //        }

        //        AddCell("Employee Name", true); AddCell("Employee Code", true);
        //        AddCell("Department", true); AddCell("Designation", true);

        //        AddCell(emp.EmpName); AddCell(emp.EmpCode); AddCell(deptName); AddCell(emp.Designation);

        //        AddCell("Month/Year", true); AddCell("Date of Joining", true);
        //        AddCell("Bank Name || A/C No", true); AddCell("IFSC", true);

        //        AddCell($"{month} {year}");
        //        AddCell(emp.DOJ?.ToString("dd-MMM-yyyy") ?? "-");
        //        AddCell($"{es.BankName} ({es.BankACNo})");
        //        AddCell(es.BankIFSC);

        //        // ALWAYS SHOW PAN / AADHAR
        //        AddCell("Aadhar", true); AddCell($"{emp.AadhaarNo}");
        //        AddCell("PAN", true); AddCell($"{emp.PAN}");

        //        // === PF BLOCK (SHOW PF OR NIL) ===
        //        AddCell("PF No", true); AddCell(emp.PFInd == true ? emp.PFNo ?? "-" : "NIL");
        //        AddCell("UAN", true); AddCell(emp.PFInd == true ? emp.UAN ?? "-" : "NIL");

        //        // === ESI BLOCK (SHOW ESI OR NIL) ===
        //        AddCell("ESI Number", true); AddCell(emp.ESIInd == true ? emp.ESINo ?? "-" : "NIL");
        //        AddCell("Insurance", true); AddCell(emp.IsInsuranceApplicable == true ? emp.InsuranceNo ?? "-" : "NIL");

        //        //ctc for month and ctc amount
        //        AddCell("CTC Month", true); AddCell($"{es.SalMonth}");
        //        AddCell("CTC Amount", true); AddCell($"Rs. {es.Total_Earning.ToString("0.00")}");
        //        doc.Add(empTable);

        //        // ======================================
        //        //      SALARY TABLE (6-COLUMN)
        //        // ======================================
        //        var salTable = new PdfPTable(6) { WidthPercentage = 100, SpacingBefore = 6f };
        //        salTable.SetWidths(new float[] { 25, 15, 15, 25, 15, 15 });

        //        void AddHeader(string t) =>
        //            salTable.AddCell(new PdfPCell(new Phrase(t, headFont))
        //            {
        //                BackgroundColor = primary,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Padding = 4f
        //            });

        //        AddHeader("Earnings"); AddHeader("Scale"); AddHeader("Amount");
        //        AddHeader("Deductions"); AddHeader("Scale"); AddHeader("Amount");

        //        void AddRow(string e, decimal? se, decimal? ea,
        //                    string d, decimal? sd, decimal? da)
        //        {
        //            salTable.AddCell(new PdfPCell(new Phrase(e, textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(se?.ToString("0.00") ?? "-", textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(ea?.ToString("0.00") ?? "-", textFont)));

        //            salTable.AddCell(new PdfPCell(new Phrase(d, textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(sd?.ToString("0.00") ?? "-", textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(da?.ToString("0.00") ?? "-", textFont)));
        //        }

        //        // Earnings & Deductions Rows
        //       // AddRow("Basic", es.Scale_Basic, es.Basic, "PF (Employee)", es.Scale_PF_Employee, es.PF_Employee);
        //       // AddRow("HRA", es.Scale_HRA, es.HRA, "ESIC (Employee)", es.Scale_ESIC_Employee, es.ESIC_Employee);

        //       // AddRow("Basic", es.Scale_Basic, es.Basic, "PF", (es.Scale_PF_Employee + es.Scale_PF_Employer), (es.PF_Employee + es.PF_Employer));

        //        AddRow("Basic", es.Scale_Basic, es.Basic, "PF", (es.Scale_PF_Employee), (es.PF_Employee));
        //        //AddRow("HRA", es.Scale_HRA, es.HRA, "ESIC", (es.Scale_ESIC_Employee + es.Scale_ESIC_Employer), (es.ESIC_Employee + es.ESIC_Employer));

        //        AddRow("DA", es.Scale_DA, es.DA, "ESIC", es.Scale_ESIC_Employee, es.ESIC_Employee);
        //        //AddRow("Conveyance", es.Scale_Conv_Allow, es.Conv_Allow, "Advance", es.Scale_Deduction_Advance, es.Deduction_Advance);
        //        //AddRow("Education Allow", es.Scale_Edu_Allow, es.Edu_Allow, "Bonus Deduction", es.Scale_Deduction_Bonus, es.Deduction_Bonus);
        //        //AddRow("Special Allow", es.Scale_Spl_Allow, es.Spl_Allow, "Leave Deduction", es.Scale_Deduction_Leave, es.Deduction_Leave);
        //        AddRow("Special Allow", es.Scale_Spl_Allow, es.Spl_Allow, "Pro Tax Deduction", es.ProTax_Deduction, es.ProTax_Deduction);

        //        //AddRow("Bonus", es.Scale_Earning_Bonus, es.Earning_Bonus, "Pro Tax Deduction", null, es.ProTax_Deduction);
        //        var employeeScaleDeduction = es.Scale_PF_Employee + es.Scale_ESIC_Employee + (es.ProTax_Deduction ?? 0);
        //        var employeeDeduction = es.PF_Employee + es.ESIC_Employee + (es.ProTax_Deduction ?? 0);
        //        var grossScale = es.Scale_Basic + es.Scale_DA + es.Scale_Spl_Allow;
        //        var grossAmount = es.Basic + es.DA + es.Spl_Allow;
        //        // Totals
        //        //AddRow("Gross (A)", es.Scale_Total_Earning, es.Total_Earning, "Total Deduction (B)", es.Scale_Total_Deduction, es.Total_Deduction);
        //        AddRow("Gross (A)", grossScale, grossAmount, "Total Deduction (B)", employeeScaleDeduction, employeeDeduction);
        //        doc.Add(salTable);


        //        // === NET PAY ===
        //        var net = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 6f };
        //        net.SetWidths(new float[] { 70, 30 });

        //        net.AddCell(new PdfPCell(new Phrase(
        //            $"Net Pay (in words): {NumberToWords((int)es.PaidAmt).ToUpper()} ONLY",
        //            labelFont)));

        //        net.AddCell(new PdfPCell(new Phrase("Net Pay (A-B): Rs. " + es.PaidAmt.ToString("0.00"), labelFont))
        //        {
        //            HorizontalAlignment = Element.ALIGN_RIGHT
        //        });

        //        doc.Add(net);


        //        // ===============================
        //        // === ATTENDANCE & LEAVE SUMMARY
        //        // ===============================
        //        var summaryItems = new List<(string Label, string Value)>
        //            {
        //                ("Working Days", es.WorkDays.ToString()),
        //                ("Payable Days", es.PrsDay.ToString()),
        //                ("Present", present.ToString()),
        //                ("Absent", absent.ToString()),
        //                ("Leave", leave.ToString()),
        //                ("Off", off.ToString())
        //            };

        //        if (nh > 0) summaryItems.Add(("NH", nh.ToString()));

        //        int applicableLeaveTypes = 0;
        //        if (emp.IsPLApplicable == true) { summaryItems.Add(("Remaining PL", remainingPaid.ToString("0.0"))); applicableLeaveTypes++; }
        //        if (emp.IsCLApplicable == true) { summaryItems.Add(("Remaining CL", remainingCasual.ToString("0.0"))); applicableLeaveTypes++; }
        //        if (emp.IsFLApplicable == true) { summaryItems.Add(("Remaining FL", remainingFestival.ToString("0.0"))); applicableLeaveTypes++; }

        //        if (applicableLeaveTypes >= 2)
        //        {
        //            decimal totalRemaining = (leaveTxn?.RemainingPaidLeave ?? 0) + (leaveTxn?.RemainingCasualLeave ?? 0) + (leaveTxn?.RemainingFestivalLeave ?? 0);
        //            summaryItems.Add(("Total Remaining", totalRemaining.ToString("0.0")));
        //        }

        //        PdfPTable summaryTable = new PdfPTable(summaryItems.Count)
        //        {
        //            WidthPercentage = 100,
        //            SpacingBefore = 6f,
        //            SpacingAfter = 4f
        //        };

        //        foreach (var item in summaryItems)
        //        {
        //            summaryTable.AddCell(new PdfPCell(new Phrase(item.Label, labelFont))
        //            {
        //                BackgroundColor = lightGray,
        //                BorderColor = BaseColor.GRAY,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Padding = 3f
        //            });
        //        }

        //        foreach (var item in summaryItems)
        //        {
        //            summaryTable.AddCell(new PdfPCell(new Phrase(item.Value, textFont))
        //            {
        //                BorderColor = BaseColor.GRAY,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Padding = 3f
        //            });
        //        }

        //        doc.Add(summaryTable);



        //        // === FOOTER ===
        //        PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 4f };
        //        footer.AddCell(new PdfPCell(new Phrase(
        //            "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
        //            "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
        //            FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE)))
        //        {
        //            BackgroundColor = primary,
        //            Border = Rectangle.NO_BORDER,
        //            HorizontalAlignment = Element.ALIGN_CENTER,
        //            Padding = 4f
        //        });

        //        doc.Add(footer);
        //        doc.Close();

        //        return File(ms.ToArray(), "application/pdf", $"{emp.EmpCode}_{month}_{year}_SalarySlip.pdf");
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest($"Error: {ex.Message}");
        //    }
        //}

        [HttpGet("ExportSalarySlipPdf")]
        public async Task<IActionResult> ExportSalarySlipPdf(string empCode, string month, int year)
        {
            try
            {
                // 🔹 Fetch Employee
                var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode == empCode);
                if (emp == null) return NotFound("Employee not found.");

                // 🔹 Fetch Processed Salary Slip
                var sal = await _salaryProcessService.ProcessSalarySlip(emp.Id, month, year, empCode);
                if (sal == null || sal.EmployeeSalary == null)
                    return NotFound($"Salary record not found for {month} {year}.");

                var es = sal.EmployeeSalary;

                // 🔹 Department Name
                var deptName = await _context.Departments
                    .Where(d => d.Id == emp.DeptId)
                    .Select(d => d.DeptName)
                    .FirstOrDefaultAsync() ?? "-";

                // 🔹 Leave Summary
                var leaveTxn = await _context.EmployeeLeaveTransactions
                    .Where(l => l.EmpCode == empCode && l.IsActive)
                    .OrderByDescending(l => l.CreatedDate)
                    .FirstOrDefaultAsync();

                decimal remainingPaid = leaveTxn?.RemainingPaidLeave ?? 0;
                decimal remainingCasual = leaveTxn?.RemainingCasualLeave ?? 0;
                decimal remainingFestival = leaveTxn?.RemainingFestivalLeave ?? 0;

                // 🔹 Attendance
                int monthNum = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
                var attendance = await _context.EmployeeAttendanceDaily
                    .Where(a => a.EmpCode == empCode && a.AttendanceDate.Month == monthNum && a.AttendanceDate.Year == year && a.IsActive)
                    .ToListAsync();

                int present = attendance.Count(a => a.AttendanceStatus == "Present");
                int absent = attendance.Count(a => a.AttendanceStatus == "Absent");
                int leave = attendance.Count(a => a.AttendanceStatus.Contains("Leave"));
                int off = attendance.Count(a => a.AttendanceStatus.Contains("Off"));
                int nh = attendance.Count(a => a.AttendanceStatus.Contains("NH/A")) +
                         attendance.Count(a => a.AttendanceStatus.Contains("NH/P"));

                // === PDF GENERATION ===
                using var ms = new MemoryStream();
                var doc = new Document(PageSize.A5.Rotate(), 20f, 20f, 25f, 25f);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                BaseColor primary = new BaseColor(14, 116, 144);
                BaseColor lightGray = new BaseColor(240, 240, 240);
                BaseColor white = BaseColor.WHITE;

                var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, white);
                var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.BLACK);
                var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);

                // === HEADER ===
                var header = new PdfPTable(2) { WidthPercentage = 100 };
                header.SetWidths(new float[] { 20, 80 });

                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
                Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
                if (logo != null) logo.ScaleAbsolute(105f, 35f);

                header.AddCell(logo != null
                    ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER }
                    : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

                header.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS\nSalary Slip", headFont))
                {
                    Border = Rectangle.NO_BORDER,
                    BackgroundColor = primary,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    Padding = 6f
                });

                doc.Add(header);

                // ======================================
                //        EMPLOYEE DETAILS 4 COLUMN
                // ======================================
                PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f };
                empTable.SetWidths(new float[] { 25, 25, 25, 25 });

                void AddCell(string txt, bool isHeader = false)
                {
                    empTable.AddCell(new PdfPCell(new Phrase(txt, isHeader ? headFont : textFont))
                    {
                        BackgroundColor = isHeader ? primary : white,
                        BorderColor = BaseColor.GRAY,
                        Padding = 3f
                    });
                }

                AddCell("Employee Name", true); AddCell("Employee Code", true);
                AddCell("Department", true); AddCell("Designation", true);

                AddCell(emp.EmpName); AddCell(emp.EmpCode); AddCell(deptName); AddCell(emp.Designation);

                AddCell("Month/Year", true); AddCell("Date of Joining", true);
                AddCell("Bank Name || A/C No", true); AddCell("IFSC", true);

                AddCell($"{month} {year}");
                AddCell(emp.DOJ?.ToString("dd-MMM-yyyy") ?? "-");
                AddCell($"{es.BankName} ({es.BankACNo})");
                AddCell(es.BankIFSC);

                // ALWAYS SHOW PAN / AADHAR
                AddCell("Aadhar", true); AddCell($"{emp.AadhaarNo}");
                AddCell("PAN", true); AddCell($"{emp.PAN}");

                // === PF BLOCK (SHOW PF OR NIL) ===
                AddCell("PF No", true); AddCell(emp.PFInd == true ? emp.PFNo ?? "-" : "NIL");
                AddCell("UAN", true); AddCell(emp.PFInd == true ? emp.UAN ?? "-" : "NIL");

                // === ESI BLOCK (SHOW ESI OR NIL) ===
                AddCell("ESI Number", true); AddCell(emp.ESIInd == true ? emp.ESINo ?? "-" : "NIL");
                AddCell("Insurance", true); AddCell(emp.IsInsuranceApplicable == true ? emp.InsuranceNo ?? "-" : "NIL");

                doc.Add(empTable);

                // ======================================
                //      SALARY TABLE (6-COLUMN)
                // ======================================
                var salTable = new PdfPTable(6) { WidthPercentage = 100, SpacingBefore = 6f };
                salTable.SetWidths(new float[] { 25, 15, 15, 25, 15, 15 });

                void AddHeader(string t) =>
                    salTable.AddCell(new PdfPCell(new Phrase(t, headFont))
                    {
                        BackgroundColor = primary,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 4f
                    });

                AddHeader("Earnings"); AddHeader("Scale"); AddHeader("Amount");
                AddHeader("Deductions"); AddHeader("Scale"); AddHeader("Amount");

                void AddRow(string e, decimal? se, decimal? ea,
                            string d, decimal? sd, decimal? da)
                {
                    salTable.AddCell(new PdfPCell(new Phrase(e, textFont)));
                    salTable.AddCell(new PdfPCell(new Phrase(se?.ToString("0.00") ?? "-", textFont)));
                    salTable.AddCell(new PdfPCell(new Phrase(ea?.ToString("0.00") ?? "-", textFont)));

                    salTable.AddCell(new PdfPCell(new Phrase(d, textFont)));
                    salTable.AddCell(new PdfPCell(new Phrase(sd?.ToString("0.00") ?? "-", textFont)));
                    salTable.AddCell(new PdfPCell(new Phrase(da?.ToString("0.00") ?? "-", textFont)));
                }

                // Earnings & Deductions Rows
                // AddRow("Basic", es.Scale_Basic, es.Basic, "PF (Employee)", es.Scale_PF_Employee, es.PF_Employee);
                // AddRow("HRA", es.Scale_HRA, es.HRA, "ESIC (Employee)", es.Scale_ESIC_Employee, es.ESIC_Employee);

                AddRow("Basic", es.Scale_Basic, es.Basic, "PF", (es.Scale_PF_Employee + es.Scale_PF_Employer), (es.PF_Employee + es.PF_Employer));
                AddRow("HRA", es.Scale_HRA, es.HRA, "ESIC", (es.Scale_ESIC_Employee + es.Scale_ESIC_Employer), (es.ESIC_Employee + es.ESIC_Employer));

                AddRow("DA", es.Scale_DA, es.DA, "TDS", es.Scale_TDS, es.TDS);
                AddRow("Conveyance", es.Scale_Conv_Allow, es.Conv_Allow, "Advance", es.Scale_Deduction_Advance, es.Deduction_Advance);
                AddRow("Education Allow", es.Scale_Edu_Allow, es.Edu_Allow, "Bonus Deduction", es.Scale_Deduction_Bonus, es.Deduction_Bonus);
                AddRow("Special Allow", es.Scale_Spl_Allow, es.Spl_Allow, "Leave Deduction", es.Scale_Deduction_Leave, es.Deduction_Leave);
                AddRow("Bonus", es.Scale_Earning_Bonus, es.Earning_Bonus, "Pro Tax Deduction", null, es.ProTax_Deduction);

                // Totals
                AddRow("Total Earnings", es.Scale_Total_Earning, es.Total_Earning, "Total Deduction", es.Scale_Total_Deduction, es.Total_Deduction);

                doc.Add(salTable);



                // === NET PAY ===
                var net = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 6f };
                net.SetWidths(new float[] { 70, 30 });

                net.AddCell(new PdfPCell(new Phrase(
                    $"Net Pay (in words): {NumberToWords((int)es.PaidAmt).ToUpper()} ONLY",
                    labelFont)));

                net.AddCell(new PdfPCell(new Phrase("₹ " + es.PaidAmt.ToString("0.00"), labelFont))
                {
                    HorizontalAlignment = Element.ALIGN_RIGHT
                });

                doc.Add(net);

                // ===============================
                // === ATTENDANCE & LEAVE SUMMARY
                // ===============================
                var summaryItems = new List<(string Label, string Value)>
                    {
                        ("Working Days", es.WorkDays.ToString()),
                        ("Payable Days", es.PrsDay.ToString()),
                        ("Present", present.ToString()),
                        ("Absent", absent.ToString()),
                        ("Leave", leave.ToString()),
                        ("Off", off.ToString())
                    };

                if (nh > 0) summaryItems.Add(("NH", nh.ToString()));

                int applicableLeaveTypes = 0;
                if (emp.IsPLApplicable == true) { summaryItems.Add(("Remaining PL", remainingPaid.ToString("0.0"))); applicableLeaveTypes++; }
                if (emp.IsCLApplicable == true) { summaryItems.Add(("Remaining CL", remainingCasual.ToString("0.0"))); applicableLeaveTypes++; }
                if (emp.IsFLApplicable == true) { summaryItems.Add(("Remaining FL", remainingFestival.ToString("0.0"))); applicableLeaveTypes++; }

                if (applicableLeaveTypes >= 2)
                {
                    decimal totalRemaining = (leaveTxn?.RemainingPaidLeave ?? 0) + (leaveTxn?.RemainingCasualLeave ?? 0) + (leaveTxn?.RemainingFestivalLeave ?? 0);
                    summaryItems.Add(("Total Remaining", totalRemaining.ToString("0.0")));
                }

                PdfPTable summaryTable = new PdfPTable(summaryItems.Count)
                {
                    WidthPercentage = 100,
                    SpacingBefore = 6f,
                    SpacingAfter = 4f
                };

                foreach (var item in summaryItems)
                {
                    summaryTable.AddCell(new PdfPCell(new Phrase(item.Label, labelFont))
                    {
                        BackgroundColor = lightGray,
                        BorderColor = BaseColor.GRAY,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 3f
                    });
                }

                foreach (var item in summaryItems)
                {
                    summaryTable.AddCell(new PdfPCell(new Phrase(item.Value, textFont))
                    {
                        BorderColor = BaseColor.GRAY,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 3f
                    });
                }

                doc.Add(summaryTable);


                // === FOOTER ===
                PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 4f };
                footer.AddCell(new PdfPCell(new Phrase(
                    "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
                    "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
                    FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE)))
                {
                    BackgroundColor = primary,
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_CENTER,
                    Padding = 4f
                });

                doc.Add(footer);
                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"{emp.EmpCode}_{month}_{year}_SalarySlip.pdf");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }










        //[HttpGet("ExportSalarySlipPdf")]
        //public async Task<IActionResult> ExportSalarySlipPdf(string empCode, string month, int year)
        //{
        //    try
        //    {
        //        // 🔹 Fetch Employee
        //        var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode == empCode);
        //        if (emp == null) return NotFound("Employee not found.");

        //        // 🔹 Fetch Processed Salary Slip
        //        var sal = await _salaryProcessService.ProcessSalarySlip(emp.Id, month, year, empCode);

        //        if (sal == null || sal.EmployeeSalary == null)
        //            return NotFound($"Salary record not found for {month} {year}.");

        //        var es = sal.EmployeeSalary;

        //        // 🔹 Department Name
        //        var deptName = await _context.Departments
        //            .Where(d => d.Id == emp.DeptId)
        //            .Select(d => d.DeptName)
        //            .FirstOrDefaultAsync() ?? "-";

        //        // 🔹 Leave Summary
        //        var leaveTxn = await _context.EmployeeLeaveTransactions
        //            .Where(l => l.EmpCode == empCode && l.IsActive)
        //            .OrderByDescending(l => l.CreatedDate)
        //            .FirstOrDefaultAsync();

        //        decimal remainingPaid = leaveTxn?.RemainingPaidLeave ?? 0;
        //        decimal remainingCasual = leaveTxn?.RemainingCasualLeave ?? 0;
        //        decimal remainingFestival = leaveTxn?.RemainingFestivalLeave ?? 0;

        //        // 🔹 Attendance
        //        int monthNum = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
        //        var attendance = await _context.EmployeeAttendanceDaily
        //            .Where(a => a.EmpCode == empCode && a.AttendanceDate.Month == monthNum && a.AttendanceDate.Year == year && a.IsActive)
        //            .ToListAsync();

        //        int present = attendance.Count(a => a.AttendanceStatus == "Present");
        //        int absent = attendance.Count(a => a.AttendanceStatus == "Absent");
        //        int leave = attendance.Count(a => a.AttendanceStatus.Contains("Leave"));
        //        int off = attendance.Count(a => a.AttendanceStatus.Contains("Off"));
        //        int nh = attendance.Count(a => a.AttendanceStatus.Contains("NH/A")) +
        //                 attendance.Count(a => a.AttendanceStatus.Contains("NH/P"));

        //        // === PDF GENERATION ===
        //        using var ms = new MemoryStream();
        //        var doc = new Document(PageSize.A5.Rotate(), 20f, 20f, 25f, 25f);
        //        PdfWriter.GetInstance(doc, ms);
        //        doc.Open();

        //        BaseColor primary = new BaseColor(14, 116, 144);
        //        BaseColor lightGray = new BaseColor(240, 240, 240);
        //        BaseColor white = BaseColor.WHITE;

        //        var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, white);
        //        var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.BLACK);
        //        var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);

        //        // === HEADER ===
        //        var header = new PdfPTable(2) { WidthPercentage = 100 };
        //        header.SetWidths(new float[] { 20, 80 });

        //        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
        //        Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
        //        if (logo != null) logo.ScaleAbsolute(105f, 35f);

        //        header.AddCell(logo != null
        //            ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER }
        //            : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

        //        header.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS\nSalary Slip", headFont))
        //        {
        //            Border = Rectangle.NO_BORDER,
        //            BackgroundColor = primary,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            Padding = 6f
        //        });

        //        doc.Add(header);

        //        // ======================================
        //        //        EMPLOYEE DETAILS 4 COLUMN
        //        // ======================================
        //        PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f };
        //        empTable.SetWidths(new float[] { 25, 25, 25, 25 });

        //        void AddCell(string txt, bool isHeader = false)
        //        {
        //            empTable.AddCell(new PdfPCell(new Phrase(txt, isHeader ? headFont : textFont))
        //            {
        //                BackgroundColor = isHeader ? primary : white,
        //                BorderColor = BaseColor.GRAY,
        //                Padding = 3f
        //            });
        //        }

        //        AddCell("Employee Name", true); AddCell("Employee Code", true);
        //        AddCell("Department", true); AddCell("Designation", true);

        //        AddCell(emp.EmpName); AddCell(emp.EmpCode); AddCell(deptName); AddCell(emp.Designation);

        //        AddCell("Month/Year", true); AddCell("Date of Joining", true);
        //        AddCell("Bank Name || A/C No", true); AddCell("IFSC", true);

        //        AddCell($"{month} {year}");
        //        AddCell(emp.DOJ?.ToString("dd-MMM-yyyy") ?? "-");
        //        AddCell($"{es.BankName} ({es.BankACNo})");
        //        AddCell(es.BankIFSC);

        //        // ALWAYS SHOW PAN / AADHAR
        //        AddCell("Aadhar", true);
        //        AddCell($"{emp.AadhaarNo}");
        //        AddCell("PAN", true); // empty cell to maintain alignment
        //        AddCell($"{emp.PAN}");

        //        // === PF BLOCK (SHOW PF OR NIL) ===
        //        AddCell("PF No", true);
        //        AddCell(emp.PFInd == true ? emp.PFNo ?? "-" : "NIL");
        //        AddCell("UAN", true);
        //        AddCell(emp.PFInd == true ? emp.UAN ?? "-" : "NIL");

        //        // === ESI BLOCK (SHOW ESI OR NIL) ===
        //        AddCell("ESI Number", true);
        //        AddCell(emp.ESIInd == true ? emp.ESINo ?? "-" : "NIL");
        //        AddCell("Insurance", true);
        //        AddCell(emp.IsInsuranceApplicable == true ? emp.InsuranceNo ?? "-" : "NIL");

        //        doc.Add(empTable);

        //        // ======================================
        //        //      SALARY TABLE (6-COLUMN)
        //        // ======================================
        //        var salTable = new PdfPTable(6) { WidthPercentage = 100, SpacingBefore = 6f };
        //        salTable.SetWidths(new float[] { 25, 15, 15, 25, 15, 15 });

        //        void AddHeader(string t) =>
        //            salTable.AddCell(new PdfPCell(new Phrase(t, headFont))
        //            {
        //                BackgroundColor = primary,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Padding = 4f
        //            });

        //        AddHeader("Earnings"); AddHeader("Scale"); AddHeader("Amount");
        //        AddHeader("Deductions"); AddHeader("Scale"); AddHeader("Amount");

        //        void AddRow(string e, decimal? se, decimal? ea,
        //                    string d, decimal? sd, decimal? da)
        //        {
        //            salTable.AddCell(new PdfPCell(new Phrase(e, textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(se?.ToString("0.00") ?? "-", textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(ea?.ToString("0.00") ?? "-", textFont)));

        //            salTable.AddCell(new PdfPCell(new Phrase(d, textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(sd?.ToString("0.00") ?? "-", textFont)));
        //            salTable.AddCell(new PdfPCell(new Phrase(da?.ToString("0.00") ?? "-", textFont)));
        //        }

        //        // Earnings & Deductions Rows
        //        AddRow("Basic", es.Scale_Basic, es.Basic,
        //               "PF (Employee)", es.Scale_PF_Employee, es.PF_Employee);

        //        AddRow("HRA", es.Scale_HRA, es.HRA,
        //               "ESIC (Employee)", es.Scale_ESIC_Employee, es.ESIC_Employee);

        //        AddRow("DA", es.Scale_DA, es.DA,
        //               "TDS", es.Scale_TDS, es.TDS);

        //        AddRow("Conveyance", es.Scale_Conv_Allow, es.Conv_Allow,
        //               "Advance", es.Scale_Deduction_Advance, es.Deduction_Advance);

        //        AddRow("Education Allow", es.Scale_Edu_Allow, es.Edu_Allow,
        //               "Bonus Deduction", es.Scale_Deduction_Bonus, es.Deduction_Bonus);

        //        AddRow("Special Allow", es.Scale_Spl_Allow, es.Spl_Allow,
        //               "Leave Deduction", es.Scale_Deduction_Leave, es.Deduction_Leave);

        //        AddRow("Bonus", es.Scale_Earning_Bonus, es.Earning_Bonus,
        //               "", null, null);

        //        // Totals
        //        AddRow("Total Earnings", es.Scale_Total_Earning, es.Total_Earning,
        //               "Total Deduction", es.Scale_Total_Deduction, es.Total_Deduction);

        //        doc.Add(salTable);

        //        // ===============================
        //        // === ATTENDANCE SUMMARY ========
        //        // ===============================
        //        var summaryItems = new List<(string Label, string Value)>
        //{
        //    ("Working Days", es.WorkDays.ToString()),
        //    ("Payable Days", es.PrsDay.ToString()),
        //    ("Present", present.ToString()),
        //    ("Absent", absent.ToString()),
        //    ("Leave", leave.ToString()),
        //    ("Off", off.ToString())
        //};

        //        if (nh > 0) summaryItems.Add(("NH", nh.ToString()));

        //        PdfPTable summary = new PdfPTable(summaryItems.Count)
        //        {
        //            WidthPercentage = 100,
        //            SpacingBefore = 6f
        //        };

        //        foreach (var item in summaryItems)
        //            summary.AddCell(new PdfPCell(new Phrase(item.Label, labelFont)) { BackgroundColor = lightGray });

        //        foreach (var item in summaryItems)
        //            summary.AddCell(new PdfPCell(new Phrase(item.Value, textFont)));

        //        doc.Add(summary);

        //        // === NET PAY ===
        //        var net = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 6f };
        //        net.SetWidths(new float[] { 70, 30 });

        //        net.AddCell(new PdfPCell(new Phrase(
        //            $"Net Pay (in words): {NumberToWords((int)es.PaidAmt).ToUpper()} ONLY",
        //            labelFont)));

        //        net.AddCell(new PdfPCell(new Phrase("₹ " + es.PaidAmt.ToString("0.00"), labelFont))
        //        {
        //            HorizontalAlignment = Element.ALIGN_RIGHT
        //        });

        //        doc.Add(net);

        //        // === FOOTER ===
        //        //PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 4f };
        //        //footer.AddCell(new PdfPCell(new Phrase(
        //        //    "LIVELIHOOD SYSTEMS | Contact: +91-943130XXXX",
        //        //    FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE)))
        //        //{
        //        //    BackgroundColor = primary,
        //        //    Border = Rectangle.NO_BORDER,
        //        //    HorizontalAlignment = Element.ALIGN_CENTER,
        //        //    Padding = 4f
        //        //});



        //        // === FOOTER ===
        //        PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 4f };
        //        footer.AddCell(new PdfPCell(new Phrase(
        //            "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
        //            "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
        //            FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE)))
        //        {
        //            BackgroundColor = primary,
        //            Border = Rectangle.NO_BORDER,
        //            HorizontalAlignment = Element.ALIGN_CENTER,
        //            Padding = 4f
        //        });

        //        doc.Add(footer);
        //        doc.Close();

        //        return File(ms.ToArray(), "application/pdf", $"{emp.EmpCode}_{month}_{year}_SalarySlip.pdf");
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest($"Error: {ex.Message}");
        //    }
        //}



        //below are the working codes of salary slip pdf generation.


        //[HttpGet("ExportSalarySlipPdf")]
        //public async Task<IActionResult> ExportSalarySlipPdf(string empCode, string month, int year)
        //{
        //    try
        //    {
        //        // 🔹 Fetch Employee Info
        //        var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode == empCode);
        //        if (emp == null) return NotFound("Employee not found.");

        //        // 🔹 Fetch Salary Info (Processed Salary Slip)
        //        var sal = await _salaryProcessService.ProcessSalarySlip(emp.Id, month, year, empCode);

        //        if (sal == null) return NotFound($"Salary record not found for {month} {year}.");
        //        if (sal.EmployeeSalary == null) return NotFound($"Salary record not found for {month} {year}.");

        //        // 🔹 Department Name
        //        var deptName = await _context.Departments
        //            .Where(d => d.Id == emp.DeptId)
        //            .Select(d => d.DeptName)
        //            .FirstOrDefaultAsync() ?? "-";

        //        // 🔹 Leave Summary
        //        var leaveTxn = await _context.EmployeeLeaveTransactions
        //            .Where(l => l.EmpCode == empCode && l.IsActive)
        //            .OrderByDescending(l => l.CreatedDate)
        //            .FirstOrDefaultAsync();

        //        decimal remainingPaid = leaveTxn?.RemainingPaidLeave ?? 0;
        //        decimal remainingCasual = leaveTxn?.RemainingCasualLeave ?? 0;
        //        decimal remainingFestival = leaveTxn?.RemainingFestivalLeave ?? 0;
        //        decimal totalRemaining = leaveTxn?.TotalRemainingLeave ?? 0;

        //        // 🔹 Attendance
        //        int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
        //        var attendance = await _context.EmployeeAttendanceDaily
        //            .Where(a => a.EmpCode == empCode && a.AttendanceDate.Month == monthNumber && a.AttendanceDate.Year == year && a.IsActive)
        //            .ToListAsync();

        //        int present = attendance.Count(a => a.AttendanceStatus == "Present");
        //        int absent = attendance.Count(a => a.AttendanceStatus == "Absent");
        //        int leave = attendance.Count(a => a.AttendanceStatus.Contains("Leave"));
        //        int off = attendance.Count(a => a.AttendanceStatus.Contains("Off"));
        //        int nh = attendance.Count(a => a.AttendanceStatus.Contains("NH/A")) +
        //                 attendance.Count(a => a.AttendanceStatus.Contains("NH/P"));

        //        // 🔹 Generate PDF
        //        using var ms = new MemoryStream();
        //        var doc = new Document(PageSize.A5.Rotate(), 20f, 20f, 25f, 25f);
        //        PdfWriter.GetInstance(doc, ms);
        //        doc.Open();

        //        BaseColor primary = new BaseColor(14, 116, 144);
        //        BaseColor lightGray = new BaseColor(240, 240, 240);
        //        BaseColor white = BaseColor.WHITE;

        //        var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, white);
        //        var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.BLACK);
        //        var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);

        //        // === HEADER ===
        //        var header = new PdfPTable(2) { WidthPercentage = 100 };
        //        header.SetWidths(new float[] { 20, 80 });

        //        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
        //        Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
        //        if (logo != null) logo.ScaleAbsolute(105f, 35f);

        //        header.AddCell(logo != null
        //            ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT }
        //            : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

        //        header.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS\n Salary Slip", headFont))
        //        {
        //            Border = Rectangle.NO_BORDER,
        //            BackgroundColor = primary,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            Padding = 6f
        //        });

        //        doc.Add(header);

        //        // === EMPLOYEE DETAILS ===
        //        PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f };
        //        empTable.SetWidths(new float[] { 25, 25, 25, 25 });

        //        void AddCell(string text, bool isHeader = false)
        //        {
        //            empTable.AddCell(new PdfPCell(new Phrase(text, isHeader ? headFont : textFont))
        //            {
        //                BackgroundColor = isHeader ? primary : white,
        //                HorizontalAlignment = Element.ALIGN_LEFT,
        //                Padding = 3f,
        //                BorderColor = BaseColor.GRAY,
        //                BorderWidth = 0.5f
        //            });
        //        }

        //        AddCell("Employee Name", true); AddCell("Employee Code", true);
        //        AddCell("Department", true); AddCell("Designation", true);
        //        AddCell(emp.EmpName); AddCell(emp.EmpCode); AddCell(deptName); AddCell(emp.Designation);

        //        AddCell("Month/Year", true); AddCell("Date of Joining", true);
        //        AddCell("Bank Name || A/C No", true); AddCell("IFSC Code", true);
        //        AddCell($"{month} {year}");
        //        AddCell(emp.DOJ?.ToString("dd-MMM-yyyy") ?? "-");
        //        AddCell($"{sal.EmployeeSalary.BankName} ({sal.EmployeeSalary.BankACNo})");
        //        AddCell(sal.EmployeeSalary.BankIFSC);

        //        if (emp.PFInd == true)
        //        {
        //            AddCell("PF Number", true); AddCell(emp.PFNo ?? "-");
        //            AddCell("UAN", true); AddCell(emp.UAN ?? "-");
        //        }

        //        AddCell("PAN || Aadhar ", true);
        //        AddCell(emp.PAN + " || " + emp.AadhaarNo ?? "-");

        //        if (emp.ESIInd == true)
        //        {
        //            AddCell("ESI Number", true); AddCell(emp.ESINo ?? "-");
        //        }
        //        else
        //        {
        //            AddCell("", true); AddCell("-");
        //        }

        //        doc.Add(empTable);

        //        // === SALARY TABLE ===
        //        var salTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f };
        //        salTable.SetWidths(new float[] { 40, 20, 40, 20 });

        //        void AddHeader(string text) => salTable.AddCell(new PdfPCell(new Phrase(text, headFont))
        //        {
        //            BackgroundColor = primary,
        //            HorizontalAlignment = Element.ALIGN_CENTER,
        //            Padding = 4f,
        //            BorderColor = BaseColor.GRAY
        //        });

        //        AddHeader("Earnings"); AddHeader("Amount");
        //        AddHeader("Deductions"); AddHeader("Amount");

        //        void AddRow(string e, decimal? ea, string d, decimal? da)
        //        {
        //            salTable.AddCell(new PdfPCell(new Phrase(e, textFont)) { BorderColor = BaseColor.GRAY });
        //            salTable.AddCell(new PdfPCell(new Phrase(ea?.ToString("0.00") ?? "-", textFont)) { BorderColor = BaseColor.GRAY });
        //            salTable.AddCell(new PdfPCell(new Phrase(d, textFont)) { BorderColor = BaseColor.GRAY });
        //            salTable.AddCell(new PdfPCell(new Phrase(da?.ToString("0.00") ?? "-", textFont)) { BorderColor = BaseColor.GRAY });
        //        }

        //        AddRow("Basic", sal.EmployeeSalary.Basic, "PF (Employee)", sal.EmployeeSalary.PF_Employee);
        //        AddRow("HRA", sal.EmployeeSalary.HRA, "ESIC (Employee)", sal.EmployeeSalary.ESIC_Employee);
        //        AddRow("DA", sal.EmployeeSalary.DA, "TDS", sal.EmployeeSalary.TDS);

        //        // ⭐⭐⭐ NEW ROW ADDED (Scale Earnings + Scale Deduction)
        //        AddRow("Scale Amount", sal.EmployeeSalary.Scale_Amt, "Scale Deduction", sal.EmployeeSalary.Scale_Total_Deduction);

        //        AddRow("Conveyance", sal.EmployeeSalary.Conv_Allow, "Advance Deduction", sal.EmployeeSalary.Deduction_Advance);
        //        AddRow("Education Allowance", sal.EmployeeSalary.Edu_Allow, "Bonus Deduction", sal.EmployeeSalary.Deduction_Bonus);
        //        AddRow("Special Allowance", sal.EmployeeSalary.Spl_Allow, "Leave Deduction", sal.EmployeeSalary.Deduction_Leave);
        //        AddRow("Bonus", sal.EmployeeSalary.Earning_Bonus, "", 0);

        //        // Totals
        //        salTable.AddCell(new PdfPCell(new Phrase("Total Earnings", labelFont)) { BackgroundColor = lightGray });
        //        salTable.AddCell(new PdfPCell(new Phrase(sal.EmployeeSalary.Total_Earning.ToString("0.00"), labelFont)) { BackgroundColor = lightGray });
        //        salTable.AddCell(new PdfPCell(new Phrase("Total Deductions", labelFont)) { BackgroundColor = lightGray });
        //        salTable.AddCell(new PdfPCell(new Phrase(sal.EmployeeSalary.Total_Deduction.ToString("0.00"), labelFont)) { BackgroundColor = lightGray });

        //        doc.Add(salTable);

        //        // === ATTENDANCE & LEAVE SUMMARY ===
        //        var summaryItems = new List<(string Label, string Value)>
        //{
        //    ("Working Days", sal.EmployeeSalary.WorkDays.ToString()),
        //    ("Payble Days", sal.EmployeeSalary.PrsDay.ToString()),
        //    ("Present", present.ToString()),
        //    ("Absent", absent.ToString()),
        //    ("Leave Taken", leave.ToString()),
        //    ("Off", off.ToString()),
        //    ("NH", nh.ToString())
        //};

        //        int applicableLeaveTypes = 0;

        //        if (emp.IsPLApplicable == true)
        //        {
        //            summaryItems.Add(("Remaining PL", remainingPaid.ToString("0.0")));
        //            applicableLeaveTypes++;
        //        }
        //        if (emp.IsCLApplicable == true)
        //        {
        //            summaryItems.Add(("Remaining CL", remainingCasual.ToString("0.0")));
        //            applicableLeaveTypes++;
        //        }
        //        if (emp.IsFLApplicable == true)
        //        {
        //            summaryItems.Add(("Remaining FL", remainingFestival.ToString("0.0")));
        //            applicableLeaveTypes++;
        //        }

        //        if (applicableLeaveTypes >= 2)
        //        {
        //            summaryItems.Add(("Total Remaining", totalRemaining.ToString("0.0")));
        //        }

        //        if (nh == 0)
        //        {
        //            summaryItems.RemoveAll(item => item.Label == "NH");
        //        }

        //        PdfPTable summaryTable = new PdfPTable(summaryItems.Count)
        //        {
        //            WidthPercentage = 100,
        //            SpacingBefore = 6f,
        //            SpacingAfter = 4f
        //        };

        //        // Labels
        //        foreach (var item in summaryItems)
        //        {
        //            summaryTable.AddCell(new PdfPCell(new Phrase(item.Label, labelFont))
        //            {
        //                BackgroundColor = lightGray,
        //                BorderColor = BaseColor.GRAY,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Padding = 3f
        //            });
        //        }

        //        // Values
        //        foreach (var item in summaryItems)
        //        {
        //            summaryTable.AddCell(new PdfPCell(new Phrase(item.Value, textFont))
        //            {
        //                BorderColor = BaseColor.GRAY,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Padding = 3f
        //            });
        //        }

        //        doc.Add(summaryTable);

        //        // === NET PAY ===
        //        var net = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 6f };
        //        net.SetWidths(new float[] { 70, 30 });

        //        net.AddCell(new PdfPCell(new Phrase("Net Pay (in words): " + NumberToWords((int)sal.EmployeeSalary.PaidAmt).ToUpper() + " ONLY", labelFont))
        //        { BorderColor = BaseColor.GRAY, Padding = 4f });

        //        net.AddCell(new PdfPCell(new Phrase("₹ " + sal.EmployeeSalary.PaidAmt.ToString("0.00"), labelFont))
        //        {
        //            BorderColor = BaseColor.GRAY,
        //            HorizontalAlignment = Element.ALIGN_RIGHT,
        //            Padding = 4f
        //        });

        //        doc.Add(net);

        //        // === FOOTER ===
        //        PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 4f };
        //        footer.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
        //                "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
        //            FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE)))
        //        {
        //            BackgroundColor = primary,
        //            Border = Rectangle.NO_BORDER,
        //            HorizontalAlignment = Element.ALIGN_CENTER,
        //            Padding = 4f
        //        });

        //        doc.Add(footer);
        //        doc.Close();

        //        return File(ms.ToArray(), "application/pdf", $"{emp.EmpCode}_{month}_{year}_SalarySlip.pdf");
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest($"Error: {ex.Message}");
        //    }
        //}


        private static string NumberToWords(int number)
        {
            if (number == 0) return "zero";
            if (number < 0) return "minus " + NumberToWords(Math.Abs(number));

            string words = "";
            if ((number / 100000) > 0)
            {
                words += NumberToWords(number / 100000) + " lakh ";
                number %= 100000;
            }
            if ((number / 1000) > 0)
            {
                words += NumberToWords(number / 1000) + " thousand ";
                number %= 1000;
            }
            if ((number / 100) > 0)
            {
                words += NumberToWords(number / 100) + " hundred ";
                number %= 100;
            }
            if (number > 0)
            {
                if (words != "") words += "and ";
                string[] unitsMap = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
                              "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen",
                              "seventeen", "eighteen", "nineteen" };
                string[] tensMap = { "zero", "ten", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };

                if (number < 20)
                    words += unitsMap[number];
                else
                {
                    words += tensMap[number / 10];
                    if ((number % 10) > 0)
                        words += "-" + unitsMap[number % 10];
                }
            }

            return words.Trim();
        }




        //[HttpPost("SendMonthlyAttendanceEmails")]
        //public async Task<IActionResult> SendMonthlyAttendanceEmails(string month, int year)
        //{
        //    try
        //    {
        //        int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;

        //        // Get all active employees with email
        //        var employees = await _context.Employees
        //            .Where(e => e.IsActive == true && e.Email != null && e.Email != "" && e.EmpCode=="LHS-543")
        //            .Select(e => new { e.EmpCode, e.EmpName, e.Email })
        //            .ToListAsync();

        //        if (!employees.Any())
        //            return NotFound("No active employees found.");

        //        int total = employees.Count;
        //        int sent = 0;

        //        foreach (var emp in employees)
        //        {
        //            // 1. Generate PDF for each employee
        //            byte[] pdfBytes = await GenerateAttendancePdfBytes(emp.EmpCode, month, year);

        //            if (pdfBytes == null)
        //                continue;

        //            string fileName = $"{emp.EmpCode}_{month}_{year}_Attendance.pdf";

        //            // 2. Build email HTML
        //            string emailBody = ApplicationTemplateBuilder.BuildAttendanceNotificationEmail(
        //                emp.EmpName,
        //                "",
        //                "",
        //                month
        //            );

        //            // 3. Send Email
        //            await _emailService.SendEmailWithAttchments(new Mailrequest
        //            {
        //                Email = emp.Email,
        //                Subject = $"Attendance Report - {month} {year}",
        //                Emailbody = emailBody,
        //                Attachments = new List<(string, byte[])>
        //        {
        //            (fileName, pdfBytes)
        //        }
        //            });

        //            sent++;
        //        }

        //        return Ok(new
        //        {
        //            message = "Emails sent successfully.",
        //            totalEmployees = total,
        //            emailsSent = sent
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest($"Error: {ex.Message}");
        //    }
        //}


        [HttpPost("SendAttendanceEmailsToSelected")]
        public async Task<IActionResult> SendAttendanceEmailsToSelected([FromBody] AttendanceEmailRequest request)
        {
            try
            {
                if (request.EmpIds == null || !request.EmpIds.Any())
                    return BadRequest("No employees selected.");

                int monthNumber = DateTime.ParseExact(request.Month, "MMMM", CultureInfo.InvariantCulture).Month;

                // Fetch selected employees only
                var employees = await _context.Employees
                    .Where(e => 
                             e.IsActive == true && 
                             request.EmpIds.Contains(e.Id)
                             && e.Email != null
                             && e.Email != "")
                    .Select(e => new { e.EmpCode, e.EmpName, e.Email })
                    .ToListAsync();

                if (!employees.Any())
                    return NotFound("No valid employees found.");

                int total = employees.Count;
                int sent = 0;

                foreach (var emp in employees)
                {
                    // Generate PDF
                    byte[] pdfBytes = await GenerateAttendancePdfBytes(emp.EmpCode, request.Month, request.Year);
                    if (pdfBytes == null) continue;

                    string fileName = $"{emp.EmpCode}_{request.Month}_{request.Year}_Attendance.pdf";

                    string emailBody = ApplicationTemplateBuilder.BuildAttendanceNotificationEmail(
                        emp.EmpName, "", "", request.Month);

                    await _emailService.SendEmailWithAttchments(new Mailrequest
                    {
                        Email = emp.Email,
                        Subject = $"Attendance Report - {request.Month} {request.Year}",
                        Emailbody = emailBody,
                        Attachments = new List<(string, byte[])>
                        {
                    (fileName, pdfBytes)
                         }
                    });

                    sent++;
                }

                return Ok(new ApiResult<string>
                {
                    IsSuccessful = true,
                    Message = $"Emails sent: {sent}/{total}",
                    Data = null
                });
            }
            catch (Exception ex)
            {
                return Ok(new ApiResult<string>
                {
                    IsSuccessful = false,
                    Message = $"Error: {ex.Message}",
                    Data = null
                });
            }
        }


        private async Task<byte[]> GenerateAttendancePdfBytes(string empCode, string month, int year)
        {
            try
            {
                //make template for each document in separate cs file,like offer letter,experice letter ,releing letter ,make heaer and foter common
                //and then chenge the content as required for have to place
                //EmpName,EmpCode,Designation ect and sometext content whatever according to document.



                var data = await _service.GetEmployeeAttendanceReportAsync(empCode, month, year);
                if (data == null || data.AttendanceDays == null || !data.AttendanceDays.Any())
                    return null;

                // Normalize attendance dates
                var normalizedDays = data.AttendanceDays
                    .Select(d => { d.AttendanceDate = d.AttendanceDate.ToLocalTime().Date; return d; })
                    .ToList();

                var dayMap = normalizedDays
                    .GroupBy(d => d.AttendanceDate)
                    .Select(g => g.First())
                    .ToDictionary(d => d.AttendanceDate, d => d);

                int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
                int daysInMonth = DateTime.DaysInMonth(year, monthNumber);

                decimal totalWorkingDays = data.TotalWorkingDays;
                decimal totalPresent = data.TotalPresent;
                decimal totalLeave = data.TotalLeave;
                decimal totalAbsent = data.TotalAbsent;
                decimal totalOff = data.TotalOff;

                using (var ms = new MemoryStream())
                {
                    var doc = new Document(PageSize.A4, 35f, 35f, 40f, 60f);
                    PdfWriter.GetInstance(doc, ms);
                    doc.Open();

                    // === COLORS & FONTS ===
                    BaseColor primary = new BaseColor(14, 116, 144);
                    BaseColor lightGray = new BaseColor(240, 240, 240);
                    BaseColor white = BaseColor.WHITE;

                    //var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f, BaseColor.BLACK);
                    //var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f, BaseColor.BLACK);
                    //var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 9f, BaseColor.BLACK);
                    //var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f, white);


                    BaseFont bfUnicode = BaseFont.CreateFont(
                            BaseFont.HELVETICA,   // Or any other TTF font path like "arial.ttf"
                            BaseFont.IDENTITY_H,   // Needed for Unicode
                            BaseFont.EMBEDDED
                        );

                    var titleFont = new Font(bfUnicode, 12f, Font.BOLD, BaseColor.BLACK);
                    var labelFont = new Font(bfUnicode, 9f, Font.BOLD, BaseColor.BLACK);
                    var textFont = new Font(bfUnicode, 9f, Font.NORMAL, BaseColor.BLACK);
                    var headFont = new Font(bfUnicode, 10f, Font.BOLD, BaseColor.WHITE);


                    // === HEADER (Blue Banner with Logo) ===
                    var header = new PdfPTable(2) { WidthPercentage = 100 };
                    header.SetWidths(new float[] { 20, 80 });

                    string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
                    Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
                    if (logo != null) logo.ScaleAbsolute(105f, 30f);

                    header.AddCell(logo != null
                        ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT }
                        : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

                    header.AddCell(new PdfPCell(new Phrase($"LIVELIHOOD SYSTEMS\n Attendance Report - {data.Month} {data.Year}", headFont))
                    {
                        Border = Rectangle.NO_BORDER,
                        BackgroundColor = primary,
                        HorizontalAlignment = Element.ALIGN_RIGHT,
                        Padding = 6f
                    });

                    doc.Add(header);

                    // === EMPLOYEE INFO ===
                    PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingAfter = 8f };
                    empTable.SetWidths(new float[] { 25, 25, 25, 25 });

                    void AddEmpCell(string text, bool isHeader = false)
                    {
                        empTable.AddCell(new PdfPCell(new Phrase(text, isHeader ? labelFont : textFont))
                        {
                            BackgroundColor = isHeader ? lightGray : white,
                            HorizontalAlignment = Element.ALIGN_LEFT,
                            Padding = 4f,
                            BorderColor = BaseColor.GRAY
                        });
                    }

                    AddEmpCell("Employee Name", true); AddEmpCell("Employee Code", true);
                    AddEmpCell("Department", true); AddEmpCell("Month & Year", true);
                    AddEmpCell(data.EmpName); AddEmpCell(data.EmpCode);
                    AddEmpCell(data.Department); AddEmpCell($"{data.Month} {data.Year}");
                    doc.Add(empTable);

                    // === ATTENDANCE TABLE ===
                    var attTable = new PdfPTable(7)
                    {
                        WidthPercentage = 100,
                        HeaderRows = 1,
                        SpacingAfter = 10f
                    };
                    attTable.SetWidths(new float[] { 5, 13, 13, 10, 10, 10, 25 });

                    var fontHead = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8.5f, BaseColor.WHITE);
                    string[] headers = { "S.No", "Date", "Status", "Shift", "In Time", "Out Time", "Remarks" };
                    foreach (var h in headers)
                    {
                        attTable.AddCell(new PdfPCell(new Phrase(h, fontHead))
                        {
                            BackgroundColor = primary,
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            Padding = 3.5f,
                            BorderColor = BaseColor.GRAY
                        });
                    }

                    var fontTable = FontFactory.GetFont(FontFactory.HELVETICA, 8.5f);
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        var date = new DateTime(year, monthNumber, day).Date;
                        dayMap.TryGetValue(date, out var d);
                        float pad = 3f;

                        attTable.AddCell(new PdfPCell(new Phrase(day.ToString(), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(date.ToString("dd-MMM"), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Status ?? "Absent", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Shift ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.InTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.OutTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Remarks ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_LEFT });
                    }

                    doc.Add(attTable);

                    // === SUMMARY ===
                    var summaryItems = new List<(string Label, string Value)>
            {
                ("Working Days", totalWorkingDays.ToString()),
                ("Present", totalPresent.ToString()),
                ("Absent", totalAbsent.ToString()),
                ("Leave", totalLeave.ToString()),
                ("Off", totalOff.ToString())
            };

                    PdfPTable summaryTable = new PdfPTable(summaryItems.Count)
                    {
                        WidthPercentage = 100,
                        SpacingBefore = 6f,
                        SpacingAfter = 6f
                    };

                    foreach (var item in summaryItems)
                    {
                        summaryTable.AddCell(new PdfPCell(new Phrase(item.Label, labelFont))
                        {
                            BackgroundColor = lightGray,
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            BorderColor = BaseColor.GRAY,
                            Padding = 4f
                        });
                    }
                    foreach (var item in summaryItems)
                    {
                        summaryTable.AddCell(new PdfPCell(new Phrase(item.Value, textFont))
                        {
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            BorderColor = BaseColor.GRAY,
                            Padding = 4f
                        });
                    }
                    doc.Add(summaryTable);

                    // === DECLARATION ===
                    var fontDecl = FontFactory.GetFont(FontFactory.HELVETICA, 9f);
                    doc.Add(new Paragraph("I hereby declare that the above attendance record is true to the best of my knowledge.\n\n", fontDecl)
                    { Alignment = Element.ALIGN_LEFT });

                    var signTable = new PdfPTable(2) { WidthPercentage = 100 };
                    signTable.SetWidths(new float[] { 50, 50 });
                    var fontSign = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 9f);

                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nEmployee Signature", fontSign))
                    { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT });
                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nAuthorized Signatory", fontSign))
                    { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });
                    doc.Add(signTable);

                    // === FOOTER ===
                    PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 6f };
                    footer.AddCell(new PdfPCell(new Phrase(
                        "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
                        "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
                        FontFactory.GetFont(FontFactory.HELVETICA, 7, white)))
                    {
                        BackgroundColor = primary,
                        Border = Rectangle.NO_BORDER,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 4f
                    });
                    doc.Add(footer);

                    // CLOSE
                    doc.Close();

                    return ms.ToArray();
                }
            }
            catch
            {
                return null;
            }
        }


        #region Employee Documents
    
        [HttpGet("GenerateOfferLetter")]
        public async Task<IActionResult> GenerateOfferLetter(string empCode)
        {
            var employee = await _context.Employees
                .Where(e => e.EmpCode == empCode && e.IsActive == true)
                .FirstOrDefaultAsync();

            if (employee == null)
                return NotFound("Employee not found");

            var department = await _context.Departments
                .Where(d => d.Id == employee.DeptId)
                .FirstOrDefaultAsync();

            var emp = new EmployeePdfModel
            {
                EmpName = employee.EmpName,
                EmpCode = employee.EmpCode,
                Designation = employee.Designation,
                Department = department?.DeptName,
                JoiningDate = employee.DOJ ?? DateTime.Now
            };

            var paragraphs = new List<string>
            {
                "Dear {EmpName},",
                "We are pleased to offer you the position of {Designation} in {Department}. Your employee code will be {EmpCode}.",
                "Your joining date will be {JoiningDate}. We look forward to working with you."
            };

            var offerLetter = new OfferLetterPdf(_env.WebRootPath, emp, paragraphs);

            // Generate PDF
            byte[] pdfBytes = _pdfService.GeneratePdfAsync(offerLetter);

            // 🔽 SAVE PDF INTO AuthDocument
            var savedPath = await SaveAuthPdfAsync(
                pdfBytes,
                empCode,
                "OfferLetter"
            );

            // 🔽 OPTIONAL: Save DB entry
            if (!string.IsNullOrEmpty(savedPath))
            {
                var user = await _appUserService.GetUserAsync();

                _context.EmployeeDocuments.Add(new EmployeeDocument
                {
                    EmployeeId = employee.Id,
                    EmpCode = employee.EmpCode,
                    FileName = Path.GetFileName(savedPath),
                    FilePath = savedPath,
                    IsActive = true,
                    CreatedBy = user.Id,
                    CreatedDate = DateTime.Now
                });

                await _context.SaveChangesAsync();
            }

            // Return PDF to browser
            return File(pdfBytes, "application/pdf", "OfferLetter.pdf");
        }


        private async Task<string?> SaveAuthPdfAsync(
            byte[] pdfBytes,
            string empCode,
            string filePrefix)
        {
            try
            {
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

                var empFolder = Path.Combine(webRoot, "employee-attachments", empCode.Trim());
                var authFolder = Path.Combine(empFolder, "AuthDocument");

                if (!Directory.Exists(empFolder))
                    Directory.CreateDirectory(empFolder);

                if (!Directory.Exists(authFolder))
                    Directory.CreateDirectory(authFolder);

                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                var fileName = $"{empCode}_{filePrefix}_{timestamp}.pdf";
                var filePath = Path.Combine(authFolder, fileName);

                await System.IO.File.WriteAllBytesAsync(filePath, pdfBytes);

                return $"employee-attachments/{empCode}/AuthDocument/{fileName}"
                        .Replace("\\", "/");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving auth PDF");
                return null;
            }
        }



        [HttpGet("EmployeeAuthDocumentPdf")]
        public async Task<IActionResult> EmployeeAuthDocumentPdf(string empCode, string month, int year ,int docMasterId)
        {
            try
            {
                var data = await _service.GetEmployeeAttendanceReportAsync(empCode, month, year);
                if (data == null || data.AttendanceDays == null || !data.AttendanceDays.Any())
                    return NotFound("No data found for the given employee and month.");

                // Normalize attendance dates
                var normalizedDays = data.AttendanceDays
                    .Select(d => { d.AttendanceDate = d.AttendanceDate.ToLocalTime().Date; return d; })
                    .ToList();

                var dayMap = normalizedDays
                    .GroupBy(d => d.AttendanceDate)
                    .Select(g => g.First())
                    .ToDictionary(d => d.AttendanceDate, d => d);

                int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
                int daysInMonth = DateTime.DaysInMonth(year, monthNumber);

                decimal totalWorkingDays = data.TotalWorkingDays;
                decimal totalPresent = data.TotalPresent;
                decimal totalLeave = data.TotalLeave;
                decimal totalAbsent = data.TotalAbsent;
                decimal totalOff = data.TotalOff;

                using (var ms = new MemoryStream())
                {
                    var doc = new Document(PageSize.A4, 35f, 35f, 40f, 60f);
                    PdfWriter.GetInstance(doc, ms);
                    doc.Open();

                    // === COLORS & FONTS ===
                    BaseColor primary = new BaseColor(14, 116, 144);
                    BaseColor lightGray = new BaseColor(240, 240, 240);
                    BaseColor white = BaseColor.WHITE;

                    var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f, BaseColor.BLACK);
                    var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f, BaseColor.BLACK);
                    var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 9f, BaseColor.BLACK);
                    var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10f, white);

                    // === HEADER (Blue Banner with Logo) ===
                    var header = new PdfPTable(2) { WidthPercentage = 100 };
                    header.SetWidths(new float[] { 20, 80 });

                    string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "assets", "logo.png");
                    Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
                    if (logo != null) logo.ScaleAbsolute(105f, 30f);

                    header.AddCell(logo != null
                        ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT }
                        : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

                    header.AddCell(new PdfPCell(new Phrase($"LIVELIHOOD SYSTEMS\n Attendance Report - {data.Month} {data.Year}", headFont))
                    {
                        Border = Rectangle.NO_BORDER,
                        BackgroundColor = primary,
                        HorizontalAlignment = Element.ALIGN_RIGHT,
                        Padding = 6f
                    });

                    doc.Add(header);

                    // === REPORT TITLE ===
                    //var title = new Paragraph($"Attendance Report - {data.Month} {data.Year}", titleFont)
                    //{
                    //    Alignment = Element.ALIGN_CENTER,
                    //    SpacingAfter = 8f
                    //};
                    //doc.Add(title);

                    // === EMPLOYEE INFO ===
                    PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingAfter = 8f };
                    empTable.SetWidths(new float[] { 25, 25, 25, 25 });

                    void AddEmpCell(string text, bool isHeader = false)
                    {
                        empTable.AddCell(new PdfPCell(new Phrase(text, isHeader ? labelFont : textFont))
                        {
                            BackgroundColor = isHeader ? lightGray : white,
                            HorizontalAlignment = Element.ALIGN_LEFT,
                            Padding = 4f,
                            BorderColor = BaseColor.GRAY
                        });
                    }

                    AddEmpCell("Employee Name", true); AddEmpCell("Employee Code", true);
                    AddEmpCell("Department", true); AddEmpCell("Month & Year", true);
                    AddEmpCell(data.EmpName); AddEmpCell(data.EmpCode);
                    AddEmpCell(data.Department); AddEmpCell($"{data.Month} {data.Year}");
                    doc.Add(empTable);

                    // === ATTENDANCE TABLE ===
                    var attTable = new PdfPTable(7)
                    {
                        WidthPercentage = 100,
                        HeaderRows = 1,
                        SpacingAfter = 10f
                    };
                    attTable.SetWidths(new float[] { 5, 13, 13, 10, 10, 10, 25 });

                    var fontHead = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8.5f, BaseColor.WHITE);
                    string[] headers = { "S.No", "Date", "Status", "Shift", "In Time", "Out Time", "Remarks" };
                    foreach (var h in headers)
                    {
                        attTable.AddCell(new PdfPCell(new Phrase(h, fontHead))
                        {
                            BackgroundColor = primary,
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            Padding = 3.5f,
                            BorderColor = BaseColor.GRAY
                        });
                    }

                    var fontTable = FontFactory.GetFont(FontFactory.HELVETICA, 8.5f);
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        var date = new DateTime(year, monthNumber, day).Date;
                        dayMap.TryGetValue(date, out var d);
                        float pad = 3f;

                        attTable.AddCell(new PdfPCell(new Phrase(day.ToString(), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(date.ToString("dd-MMM"), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Status ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Shift ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.InTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.OutTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        attTable.AddCell(new PdfPCell(new Phrase(d?.Remarks ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_LEFT });
                    }

                    doc.Add(attTable);

                    // === SUMMARY (Compact 2-row format) ===
                    var summaryItems = new List<(string Label, string Value)>
                        {
                            ("Working Days", totalWorkingDays.ToString()),
                            ("Present", totalPresent.ToString()),
                            ("Absent", totalAbsent.ToString()),
                            ("Leave", totalLeave.ToString()),
                            ("Off", totalOff.ToString())
                        };

                    PdfPTable summaryTable = new PdfPTable(summaryItems.Count)
                    {
                        WidthPercentage = 100,
                        SpacingBefore = 6f,
                        SpacingAfter = 6f
                    };

                    foreach (var item in summaryItems)
                    {
                        summaryTable.AddCell(new PdfPCell(new Phrase(item.Label, labelFont))
                        {
                            BackgroundColor = lightGray,
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            BorderColor = BaseColor.GRAY,
                            Padding = 4f
                        });
                    }
                    foreach (var item in summaryItems)
                    {
                        summaryTable.AddCell(new PdfPCell(new Phrase(item.Value, textFont))
                        {
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            BorderColor = BaseColor.GRAY,
                            Padding = 4f
                        });
                    }
                    doc.Add(summaryTable);

                    // === DECLARATION + SIGNATURE ===
                    var fontDecl = FontFactory.GetFont(FontFactory.HELVETICA, 9f);
                    doc.Add(new Paragraph("I hereby declare that the above attendance record is true to the best of my knowledge.\n\n", fontDecl)
                    { Alignment = Element.ALIGN_LEFT });

                    var signTable = new PdfPTable(2) { WidthPercentage = 100 };
                    signTable.SetWidths(new float[] { 50, 50 });
                    var fontSign = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 9f);

                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nEmployee Signature", fontSign))
                    { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT });
                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nAuthorized Signatory", fontSign))
                    { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });
                    doc.Add(signTable);

                    // === FOOTER ===
                    PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 6f };
                    footer.AddCell(new PdfPCell(new Phrase(
                        "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
                        "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
                        FontFactory.GetFont(FontFactory.HELVETICA, 7, white)))
                    {
                        BackgroundColor = primary,
                        Border = Rectangle.NO_BORDER,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        Padding = 4f
                    });
                    doc.Add(footer);

                    // === CLOSE ===
                    doc.Close();
                    var fileName = $"{data.EmpCode}_{data.Month}_{data.Year}_Attendance.pdf";
                    return File(ms.ToArray(), "application/pdf", fileName);
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }























        #endregion



    }
}
