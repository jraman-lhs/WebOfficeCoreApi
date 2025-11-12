using iTextSharp.text;
using iTextSharp.text.pdf;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public AttendanceController(IAttendanceService service, ApplicationDbContext context, IWebHostEnvironment env)
        {
            _service = service;
            _context = context;
            _env = env;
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

                // === SUMMARY CALCULATION ===
                //int totalWorkingDays = normalizedDays.Count;
                //int totalPresent = normalizedDays.Count(x => x.Status?.ToLower() == "present");
                //int totalLeave = normalizedDays.Count(x => x.Status?.ToLower().Contains("leave") == true);
                //int totalAbsent = daysInMonth - totalWorkingDays;

                decimal totalWorkingDays = data.TotalWorkingDays;
                decimal totalPresent = data.TotalPresent;
                decimal totalLeave = data.TotalLeave;
                decimal totalAbsent = data.TotalAbsent;
                decimal totalOff = data.TotalOff;

                using (var ms = new MemoryStream())
                {
                    var doc = new Document(PageSize.A4, 35f, 35f, 40f, 60f); // compact single page margins
                    var writer = PdfWriter.GetInstance(doc, ms);
                    doc.Open();

                    // === HEADER ===
                    var headerTable = new PdfPTable(2)
                    {
                        WidthPercentage = 100,
                        SpacingAfter = 5f
                    };
                    headerTable.SetWidths(new float[] { 20f, 80f });

                    string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "images", "lhs_logo.png");
                    Image logo = null;
                    if (System.IO.File.Exists(logoPath))
                    {
                        logo = Image.GetInstance(logoPath);
                        logo.ScaleAbsolute(40f, 40f);
                    }

                    PdfPCell logoCell = logo != null ? new PdfPCell(logo, false) : new PdfPCell(new Phrase(""));
                    logoCell.Border = Rectangle.NO_BORDER;
                    logoCell.HorizontalAlignment = Element.ALIGN_LEFT;

                    var fontCompany = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 13, new BaseColor(14, 116, 144));
                    PdfPCell nameCell = new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS", fontCompany))
                    {
                        Border = Rectangle.NO_BORDER,
                        HorizontalAlignment = Element.ALIGN_RIGHT,
                        VerticalAlignment = Element.ALIGN_MIDDLE
                    };

                    headerTable.AddCell(logoCell);
                    headerTable.AddCell(nameCell);
                    doc.Add(headerTable);

                    // === TITLE ===
                    var fontTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12f, BaseColor.BLACK);
                    var title = new Paragraph($"Attendance Report - {data.Month} {data.Year}", fontTitle)
                    {
                        Alignment = Element.ALIGN_CENTER,
                        SpacingAfter = 8f
                    };
                    doc.Add(title);

                    // === EMPLOYEE INFO ===
                    var fontInfoHead = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f);
                    var fontInfo = FontFactory.GetFont(FontFactory.HELVETICA, 9f);
                    var infoTable = new PdfPTable(2)
                    {
                        WidthPercentage = 100,
                        SpacingAfter = 8f
                    };
                    infoTable.SetWidths(new float[] { 25f, 75f });

                    void AddRow(string label, string value)
                    {
                        infoTable.AddCell(new PdfPCell(new Phrase(label, fontInfoHead))
                        {
                            BackgroundColor = new BaseColor(235, 235, 235),
                            Padding = 4f
                        });
                        infoTable.AddCell(new PdfPCell(new Phrase(value ?? "-", fontInfo))
                        {
                            Padding = 4f
                        });
                    }

                    AddRow("Employee Name", data.EmpName);
                    AddRow("Employee Code", data.EmpCode);
                    AddRow("Department", data.Department);
                    AddRow("Month & Year", $"{data.Month} {data.Year}");
                    doc.Add(infoTable);

                    // === ATTENDANCE TABLE ===
                    var table = new PdfPTable(7)
                    {
                        WidthPercentage = 100,
                        HeaderRows = 1,
                        SpacingAfter = 10f
                    };
                    table.SetWidths(new float[] { 5f, 13f, 13f, 10f, 10f, 10f, 25f });

                    var fontTableHead = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8.5f);
                    var fontTable = FontFactory.GetFont(FontFactory.HELVETICA, 8.5f);

                    string[] headers = { "S.No", "Date", "Status", "Shift", "In Time", "Out Time", "Remarks" };
                    foreach (var h in headers)
                    {
                        table.AddCell(new PdfPCell(new Phrase(h, fontTableHead))
                        {
                            BackgroundColor = new BaseColor(220, 220, 220),
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            Padding = 3.5f
                        });
                    }

                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        var date = new DateTime(year, monthNumber, day).Date;
                        dayMap.TryGetValue(date, out var d);
                        float pad = 3f;

                        table.AddCell(new PdfPCell(new Phrase(day.ToString(), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        table.AddCell(new PdfPCell(new Phrase(date.ToString("dd-MMM"), fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        table.AddCell(new PdfPCell(new Phrase(d?.Status ?? "Absent", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        table.AddCell(new PdfPCell(new Phrase(d?.Shift ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        table.AddCell(new PdfPCell(new Phrase(d?.InTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        table.AddCell(new PdfPCell(new Phrase(d?.OutTime ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
                        table.AddCell(new PdfPCell(new Phrase(d?.Remarks ?? "-", fontTable)) { Padding = pad, HorizontalAlignment = Element.ALIGN_LEFT });
                    }

                    doc.Add(table);

                    // === FOOTER SECTION ===
                    var footerTable = new PdfPTable(1)
                    {
                        WidthPercentage = 100,
                        SpacingBefore = 5f
                    };

                    // --- SUMMARY ---
                    var fontSumHeader = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f, BaseColor.WHITE);
                    var fontSumCell = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9f, BaseColor.BLACK);
                    BaseColor summaryHeaderColor = new BaseColor(14, 116, 144);

                    var summary = new PdfPTable(5)
                    {
                        WidthPercentage = 100
                    };
                    summary.SetWidths(new float[] { 25f, 25f, 25f, 25f ,25f });

                    void AddSummary(string text, bool isHeader = false)
                    {
                        var cell = new PdfPCell(new Phrase(text, isHeader ? fontSumHeader : fontSumCell))
                        {
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            Padding = 4f,
                            BackgroundColor = isHeader ? summaryHeaderColor : BaseColor.WHITE
                        };
                        summary.AddCell(cell);
                    }

                    AddSummary("Working Days", true);
                    AddSummary("Present", true);
                    AddSummary("Absent", true);
                    AddSummary("Leave", true);
                    AddSummary("Off", true);
                    AddSummary(totalWorkingDays.ToString());
                    AddSummary(totalPresent.ToString());
                    AddSummary(totalAbsent.ToString());
                    AddSummary(totalLeave.ToString());
                    AddSummary(totalOff.ToString());

                    footerTable.AddCell(new PdfPCell(summary)
                    {
                        Border = Rectangle.NO_BORDER,
                        PaddingBottom = 6f
                    });

                    // --- DECLARATION ---
                    var fontDecl = FontFactory.GetFont(FontFactory.HELVETICA, 9f);
                    footerTable.AddCell(new PdfPCell(new Phrase(
                        "I hereby declare that the above attendance record is true to the best of my knowledge.", fontDecl))
                    {
                        Border = Rectangle.NO_BORDER,
                        PaddingBottom = 5f
                    });

                    // --- SIGNATURES ---
                    var signTable = new PdfPTable(2) { WidthPercentage = 100 };
                    signTable.SetWidths(new float[] { 50f, 50f });
                    var fontSign = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 9f);

                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nEmployee Signature", fontSign))
                    {
                        Border = Rectangle.NO_BORDER,
                        HorizontalAlignment = Element.ALIGN_LEFT,
                        PaddingTop = 3f
                    });
                    signTable.AddCell(new PdfPCell(new Phrase("_________________________\nAuthorized Signatory", fontSign))
                    {
                        Border = Rectangle.NO_BORDER,
                        HorizontalAlignment = Element.ALIGN_RIGHT,
                        PaddingTop = 3f
                    });
                    footerTable.AddCell(new PdfPCell(signTable) { Border = Rectangle.NO_BORDER });

                    // --- ADDRESS ---
                    var fontAddr = FontFactory.GetFont(FontFactory.HELVETICA, 8f);
                    string addrText =
                        "LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
                        "Email: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX";
                    footerTable.AddCell(new PdfPCell(new Phrase(addrText, fontAddr))
                    {
                        Border = Rectangle.TOP_BORDER,
                        BorderColorTop = new BaseColor(200, 200, 200),
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        PaddingTop = 5f
                    });

                    doc.Add(footerTable);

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


        //[HttpGet("ExportEmployeeAttendancePdf")]
        //public async Task<IActionResult> ExportEmployeeAttendancePdf(string empCode, string month, int year)
        //{
        //    try
        //    {
        //        var data = await _service.GetEmployeeAttendanceReportAsync(empCode, month, year);
        //        if (data == null || data.AttendanceDays == null || !data.AttendanceDays.Any())
        //            return NotFound("No data found for the given employee and month.");

        //        // Normalize attendance days
        //        var normalizedDays = data.AttendanceDays
        //            .Select(d => { d.AttendanceDate = d.AttendanceDate.ToLocalTime().Date; return d; })
        //            .ToList();

        //        var dayMap = normalizedDays
        //            .GroupBy(d => d.AttendanceDate)
        //            .Select(g => g.First())
        //            .ToDictionary(d => d.AttendanceDate, d => d);

        //        int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
        //        int daysInMonth = DateTime.DaysInMonth(year, monthNumber);

        //        // 📊 Summary
        //        int totalWorkingDays = normalizedDays.Count;
        //        int totalPresent = normalizedDays.Count(x => x.Status?.ToLower() == "present");
        //        int totalLeave = normalizedDays.Count(x => x.Status?.ToLower().Contains("leave") == true);
        //        int totalAbsent = daysInMonth - totalWorkingDays;

        //        using (var ms = new MemoryStream())
        //        {
        //            // Tighter margins for single page layout
        //            var doc = new Document(PageSize.A4, 30f, 30f, 40f, 60f);
        //            var writer = PdfWriter.GetInstance(doc, ms);
        //            doc.Open();

        //            // === HEADER ===
        //            var headerTable = new PdfPTable(2) { WidthPercentage = 100, SpacingAfter = 5f };
        //            headerTable.SetWidths(new float[] { 20f, 80f });

        //            string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "images", "lhs_logo.png");
        //            Image logo = null;
        //            if (System.IO.File.Exists(logoPath))
        //            {
        //                logo = Image.GetInstance(logoPath);
        //                logo.ScaleAbsolute(35f, 35f);
        //            }

        //            PdfPCell logoCell = logo != null ? new PdfPCell(logo, false) : new PdfPCell(new Phrase(""));
        //            logoCell.Border = Rectangle.NO_BORDER;
        //            logoCell.HorizontalAlignment = Element.ALIGN_LEFT;
        //            logoCell.VerticalAlignment = Element.ALIGN_MIDDLE;

        //            var fontCompany = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, new BaseColor(14, 116, 144));
        //            PdfPCell nameCell = new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS", fontCompany))
        //            {
        //                Border = Rectangle.NO_BORDER,
        //                HorizontalAlignment = Element.ALIGN_RIGHT,
        //                VerticalAlignment = Element.ALIGN_MIDDLE
        //            };
        //            headerTable.AddCell(logoCell);
        //            headerTable.AddCell(nameCell);
        //            doc.Add(headerTable);

        //            // === TITLE ===
        //            var fontHeader = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12);
        //            var title = new Paragraph($"Attendance Report - {data.Month} {data.Year}", fontHeader)
        //            {
        //                Alignment = Element.ALIGN_CENTER,
        //                SpacingAfter = 8f
        //            };
        //            doc.Add(title);

        //            // === EMPLOYEE INFO TABLE ===
        //            var fontTableHeader = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8);
        //            var fontTableCell = FontFactory.GetFont(FontFactory.HELVETICA, 8);
        //            var infoTable = new PdfPTable(2)
        //            {
        //                WidthPercentage = 100,
        //                SpacingAfter = 6f
        //            };
        //            infoTable.SetWidths(new float[] { 25f, 75f });

        //            void AddRow(string label, string value)
        //            {
        //                infoTable.AddCell(new PdfPCell(new Phrase(label, fontTableHeader))
        //                {
        //                    BackgroundColor = new BaseColor(240, 240, 240),
        //                    Padding = 3f
        //                });
        //                infoTable.AddCell(new PdfPCell(new Phrase(value ?? "-", fontTableCell))
        //                {
        //                    Padding = 3f
        //                });
        //            }

        //            AddRow("Employee Name", data.EmpName);
        //            AddRow("Employee Code", data.EmpCode);
        //            AddRow("Department", data.Department);
        //            AddRow("Month & Year", $"{data.Month} {data.Year}");
        //            doc.Add(infoTable);

        //            // === ATTENDANCE TABLE ===
        //            var table = new PdfPTable(7)
        //            {
        //                WidthPercentage = 100,
        //                HeaderRows = 1,
        //                SpacingAfter = 10f
        //            };
        //            table.SetWidths(new float[] { 5f, 13f, 13f, 10f, 10f, 10f, 25f });

        //            PdfPCell MakeHeader(string text) => new PdfPCell(new Phrase(text, fontTableHeader))
        //            {
        //                BackgroundColor = new BaseColor(220, 220, 220),
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Padding = 3f
        //            };

        //            string[] headers = { "S.No", "Date", "Status", "Shift", "In Time", "Out Time", "Remarks" };
        //            foreach (var h in headers)
        //                table.AddCell(MakeHeader(h));

        //            for (int day = 1; day <= daysInMonth; day++)
        //            {
        //                var date = new DateTime(year, monthNumber, day).Date;
        //                dayMap.TryGetValue(date, out var d);
        //                float pad = 2.5f;
        //                table.AddCell(new PdfPCell(new Phrase(day.ToString(), fontTableCell)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
        //                table.AddCell(new PdfPCell(new Phrase(date.ToString("dd-MMM"), fontTableCell)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
        //                table.AddCell(new PdfPCell(new Phrase(d?.Status ?? "Absent", fontTableCell)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
        //                table.AddCell(new PdfPCell(new Phrase(d?.Shift ?? "-", fontTableCell)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
        //                table.AddCell(new PdfPCell(new Phrase(d?.InTime ?? "-", fontTableCell)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
        //                table.AddCell(new PdfPCell(new Phrase(d?.OutTime ?? "-", fontTableCell)) { Padding = pad, HorizontalAlignment = Element.ALIGN_CENTER });
        //                table.AddCell(new PdfPCell(new Phrase(d?.Remarks ?? "-", fontTableCell)) { Padding = pad, HorizontalAlignment = Element.ALIGN_LEFT });
        //            }
        //            doc.Add(table);

        //            // === FOOTER (COMBINED) ===
        //            var footerTable = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 5f };

        //            // Summary
        //            var fontSumHeader = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.WHITE);
        //            var fontSumCell = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);
        //            BaseColor headerColor = new BaseColor(14, 116, 144);
        //            var summary = new PdfPTable(4) { WidthPercentage = 100 };
        //            summary.SetWidths(new float[] { 25f, 25f, 25f, 25f });

        //            void AddSummaryCell(string text, bool header = false)
        //            {
        //                var f = header ? fontSumHeader : fontSumCell;
        //                var c = new PdfPCell(new Phrase(text, f))
        //                {
        //                    HorizontalAlignment = Element.ALIGN_CENTER,
        //                    Padding = 3f
        //                };
        //                if (header) c.BackgroundColor = headerColor;
        //                summary.AddCell(c);
        //            }

        //            AddSummaryCell("Working Days", true);
        //            AddSummaryCell("Present", true);
        //            AddSummaryCell("Absent", true);
        //            AddSummaryCell("Leave", true);
        //            AddSummaryCell(totalWorkingDays.ToString());
        //            AddSummaryCell(totalPresent.ToString());
        //            AddSummaryCell(totalAbsent.ToString());
        //            AddSummaryCell(totalLeave.ToString());
        //            footerTable.AddCell(new PdfPCell(summary) { Border = Rectangle.NO_BORDER, PaddingBottom = 6f });

        //            // Declaration
        //            var fontDecl = FontFactory.GetFont(FontFactory.HELVETICA, 8.5f, BaseColor.BLACK);
        //            footerTable.AddCell(new PdfPCell(new Phrase(
        //                "I hereby declare that the above attendance record is true to the best of my knowledge.", fontDecl))
        //            {
        //                Border = Rectangle.NO_BORDER,
        //                PaddingBottom = 6f
        //            });

        //            // Signatures
        //            var signTable = new PdfPTable(2) { WidthPercentage = 100 };
        //            signTable.SetWidths(new float[] { 50f, 50f });
        //            var fontSign = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 8.5f, BaseColor.BLACK);
        //            signTable.AddCell(new PdfPCell(new Phrase("_________________________\nEmployee Signature", fontSign))
        //            {
        //                Border = Rectangle.NO_BORDER,
        //                HorizontalAlignment = Element.ALIGN_LEFT,
        //                PaddingTop = 4f
        //            });
        //            signTable.AddCell(new PdfPCell(new Phrase("_________________________\nAuthorized Signatory", fontSign))
        //            {
        //                Border = Rectangle.NO_BORDER,
        //                HorizontalAlignment = Element.ALIGN_RIGHT,
        //                PaddingTop = 4f
        //            });
        //            footerTable.AddCell(new PdfPCell(signTable) { Border = Rectangle.NO_BORDER });

        //            // Address
        //            var fontAddr = FontFactory.GetFont(FontFactory.HELVETICA, 7.5f, BaseColor.BLACK);
        //            footerTable.AddCell(new PdfPCell(new Phrase(
        //                "NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\nEmail: support@lhsindia.com | www.lhsindia.com | Contact: +91-943130XXXX",
        //                fontAddr))
        //            {
        //                Border = Rectangle.TOP_BORDER,
        //                BorderColorTop = new BaseColor(200, 200, 200),
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                PaddingTop = 4f
        //            });

        //            doc.Add(footerTable);

        //            doc.Close();
        //            var fileName = $"{data.EmpCode}_{data.Month}_{data.Year}_Attendance.pdf";
        //            return File(ms.ToArray(), "application/pdf", fileName);
        //        }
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
                // 🔹 Fetch Employee Info
                var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode == empCode);
                if (emp == null) return NotFound("Employee not found.");

                // 🔹 Fetch Salary Info
                var sal = await _context.EmployeeSalaries
                    .FirstOrDefaultAsync(s => s.EmpCode == empCode && s.SalMonth == month && s.SalYear == year);
                if (sal == null) return NotFound($"Salary record not found for {month} {year}.");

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
                decimal totalRemaining = leaveTxn?.TotalRemainingLeave ?? 0;

                // 🔹 Attendance
                int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
                var attendance = await _context.EmployeeAttendanceDaily
                    .Where(a => a.EmpCode == empCode && a.AttendanceDate.Month == monthNumber && a.AttendanceDate.Year == year)
                    .ToListAsync();

                int totalDays = DateTime.DaysInMonth(year, monthNumber);
                int present = attendance.Count(a => a.AttendanceStatus == "Present");
                int absent = attendance.Count(a => a.AttendanceStatus == "Absent");
                int leave = attendance.Count(a => a.AttendanceStatus.Contains("Leave"));
                int off = attendance.Count(a => a.AttendanceStatus.Contains("Off"));
                int nh = attendance.Count(a => a.AttendanceStatus.Contains("NH/A")) + attendance.Count(a => a.AttendanceStatus.Contains("NH/P"));

                // 🔹 Generate PDF
                using var ms = new MemoryStream();
                var doc = new Document(PageSize.A5.Rotate(), 20f, 20f, 25f, 25f);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                BaseColor primary = new BaseColor(14, 116, 144);
                BaseColor lightGray = new BaseColor(230, 230, 230);
                BaseColor white = BaseColor.WHITE;

                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 13, primary);
                var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, white); // 🔹 Reduced font
                var labelFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8, BaseColor.BLACK);
                var textFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);

                // === HEADER ===
                var header = new PdfPTable(2) { WidthPercentage = 100 };
                header.SetWidths(new float[] { 20, 80 });

                string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "images", "lhs_logo.png");
                Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
                if (logo != null) logo.ScaleAbsolute(45f, 45f);

                header.AddCell(logo != null
                    ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT, VerticalAlignment = Element.ALIGN_MIDDLE }
                    : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER });

                header.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS | Salary Slip", headFont))
                {
                    Border = Rectangle.NO_BORDER,
                    BackgroundColor = primary,
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    VerticalAlignment = Element.ALIGN_MIDDLE,
                    Padding = 6f
                });

                doc.Add(header);

                // === EMPLOYEE DETAILS TABLE ===
                PdfPTable empTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f, SpacingAfter = 6f };
                empTable.SetWidths(new float[] { 25, 25, 25, 25 });

                void AddCell(string text, bool isHeader = false)
                {
                    empTable.AddCell(new PdfPCell(new Phrase(text, isHeader ? headFont : textFont))
                    {
                        BackgroundColor = isHeader ? primary : white,
                        HorizontalAlignment = Element.ALIGN_LEFT,
                        Padding = 3f,
                        BorderColor = BaseColor.GRAY,
                        BorderWidth = 0.5f
                    });
                }

                AddCell("Employee Name", true); AddCell("Employee Code", true); AddCell("Department", true); AddCell("Designation", true);
                AddCell(emp.EmpName); AddCell(emp.EmpCode); AddCell(deptName); AddCell(emp.Designation);
                AddCell("Month/Year", true); AddCell("Date of Joining", true); AddCell("Bank Name / A/C No", true); AddCell("IFSC Code", true);
                AddCell($"{month} {year}"); AddCell(emp.DOJ?.ToString("dd-MMM-yyyy") ?? "-"); AddCell($"{sal.BankName} ({sal.BankACNo})"); AddCell(sal.BankIFSC);

                if (emp.PFInd == true)
                {
                    AddCell("PF Number", true); AddCell(emp.PFNo ?? "-"); AddCell("UAN", true); AddCell(emp.UAN ?? "-");
                }

                if (emp.ESIInd == true)
                {
                    AddCell("ESI Number", true); AddCell(emp.ESINo ?? "-"); AddCell("", true); AddCell("");
                }

                doc.Add(empTable);

                // === SALARY TABLE ===
                var salTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f, SpacingAfter = 6f };
                salTable.SetWidths(new float[] { 40, 20, 40, 20 });

                void AddHeader(string text) => salTable.AddCell(new PdfPCell(new Phrase(text, headFont))
                {
                    BackgroundColor = primary,
                    HorizontalAlignment = Element.ALIGN_CENTER,
                    Padding = 4f,
                    BorderColor = BaseColor.GRAY
                });

                AddHeader("Earnings"); AddHeader("Amount");
                AddHeader("Deductions"); AddHeader("Amount");

                void AddRow(string e, decimal? ea, string d, decimal? da)
                {
                    salTable.AddCell(new PdfPCell(new Phrase(e, textFont)) { BorderColor = BaseColor.GRAY });
                    salTable.AddCell(new PdfPCell(new Phrase(ea?.ToString("0.00") ?? "-", textFont)) { BorderColor = BaseColor.GRAY });
                    salTable.AddCell(new PdfPCell(new Phrase(d, textFont)) { BorderColor = BaseColor.GRAY });
                    salTable.AddCell(new PdfPCell(new Phrase(da?.ToString("0.00") ?? "-", textFont)) { BorderColor = BaseColor.GRAY });
                }

                AddRow("Basic", sal.Basic, "PF (Employee)", sal.PF_Employee);
                AddRow("HRA", sal.HRA, "ESIC (Employee)", sal.ESIC_Employee);
                AddRow("DA", sal.DA, "TDS", sal.TDS);
                AddRow("Conveyance", sal.Conv_Allow, "Advance Deduction", sal.Deduction_Advance);
                AddRow("Education Allowance", sal.Edu_Allow, "Bonus Deduction", sal.Deduction_Bonus);
                AddRow("Special Allowance", sal.Spl_Allow, "Leave Deduction", sal.Deduction_Leave);
                AddRow("Bonus", sal.Earning_Bonus, "", 0);

                // Totals
                salTable.AddCell(new PdfPCell(new Phrase("Total Earnings", labelFont)) { BackgroundColor = lightGray, BorderColor = BaseColor.GRAY });
                salTable.AddCell(new PdfPCell(new Phrase(sal.Total_Earning.ToString("0.00"), labelFont)) { BackgroundColor = lightGray, BorderColor = BaseColor.GRAY });
                salTable.AddCell(new PdfPCell(new Phrase("Total Deductions", labelFont)) { BackgroundColor = lightGray, BorderColor = BaseColor.GRAY });
                salTable.AddCell(new PdfPCell(new Phrase(sal.Total_Deduction.ToString("0.00"), labelFont)) { BackgroundColor = lightGray, BorderColor = BaseColor.GRAY });

                doc.Add(salTable);

                // === ATTENDANCE & LEAVE SUMMARY ===
                PdfPTable attLeaveTable = new PdfPTable(8) { WidthPercentage = 100, SpacingBefore = 4f, SpacingAfter = 4f };
                attLeaveTable.SetWidths(new float[] { 12, 12, 12, 12, 12, 12, 14, 14 });

                void AddCellLite(string t, string v)
                {
                    attLeaveTable.AddCell(new PdfPCell(new Phrase(t, labelFont)) { BackgroundColor = lightGray, BorderColor = BaseColor.GRAY, Padding = 2f });
                    attLeaveTable.AddCell(new PdfPCell(new Phrase(v, textFont)) { BorderColor = BaseColor.GRAY, Padding = 2f });
                }

                AddCellLite("Working Days", totalDays.ToString());
                AddCellLite("Present", present.ToString());
                AddCellLite("Absent", absent.ToString());
                AddCellLite("Leave Taken", leave.ToString());
                AddCellLite("Off", off.ToString());
                AddCellLite("NH", nh.ToString());
                if (emp.IsPLApplicable == true) { AddCellLite("Remaing PL", remainingPaid.ToString("0.0")); }
                if (emp.IsCLApplicable == true)
                {
                    AddCellLite("Remaing CL", remainingCasual.ToString("0.0"));
                }
                if (emp.IsFLApplicable == true)
                {
                    AddCellLite("Remaing FL", remainingFestival.ToString("0.0"));
                }
                AddCellLite("Remaing Leave", totalRemaining.ToString("0.0"));

                doc.Add(attLeaveTable);

                // === NET PAY ===
                var net = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 6f };
                net.SetWidths(new float[] { 70, 30 });
                net.AddCell(new PdfPCell(new Phrase("Net Pay (in words): " + NumberToWords((int)sal.PaidAmt).ToUpper() + " ONLY", labelFont))
                { BorderColor = BaseColor.GRAY, Padding = 4f });
                net.AddCell(new PdfPCell(new Phrase("₹ " + sal.PaidAmt.ToString("0.00"), labelFont))
                { BorderColor = BaseColor.GRAY, HorizontalAlignment = Element.ALIGN_RIGHT, Padding = 4f });

                doc.Add(net);

                // === DECLARATION ===
                doc.Add(new Paragraph("This is a system-generated payslip and does not require a signature.",
                    FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 7))
                { Alignment = Element.ALIGN_CENTER, SpacingBefore = 4f });

                // === FOOTER ===
                PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 4f };
                footer.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS || NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur, Jharkhand - 831005\n" +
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
        //        // 🔹 Get Employee Info
        //        var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode == empCode);
        //        if (emp == null) return NotFound("Employee not found.");

        //        // 🔹 Get Salary Info
        //        var sal = await _context.EmployeeSalaries
        //            .FirstOrDefaultAsync(s => s.EmpCode == empCode && s.SalMonth == month && s.SalYear == year);
        //        if (sal == null) return NotFound($"Salary record not found for {month} {year}.");

        //        // 🔹 Get Department
        //        var deptName = await _context.Departments
        //            .Where(d => d.Id == emp.DeptId)
        //            .Select(d => d.DeptName)
        //            .FirstOrDefaultAsync() ?? "-";

        //        // 🔹 Get Leave Summary
        //        var leaveTxn = await _context.EmployeeLeaveTransactions
        //            .Where(l => l.EmpCode == empCode && l.IsActive)
        //            .OrderByDescending(l => l.CreatedDate)
        //            .FirstOrDefaultAsync();

        //        decimal remainingPaid = leaveTxn?.RemainingPaidLeave ?? 0;
        //        decimal remainingCasual = leaveTxn?.RemainingCasualLeave ?? 0;
        //        decimal remainingFestival = leaveTxn?.RemainingFestivalLeave ?? 0;
        //        decimal totalRemaining = leaveTxn?.TotalRemainingLeave ?? 0;

        //        // 🔹 Attendance Summary
        //        int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
        //        var attendance = await _context.EmployeeAttendanceDaily
        //            .Where(a => a.EmpCode == empCode && a.AttendanceDate.Month == monthNumber && a.AttendanceDate.Year == year)
        //            .ToListAsync();

        //        int totalDays = DateTime.DaysInMonth(year, monthNumber);
        //        int present = attendance.Count(a => a.AttendanceStatus == "Present");
        //        int absent = attendance.Count(a => a.AttendanceStatus == "Absent");
        //        int leave = attendance.Count(a => a.AttendanceStatus.Contains("Leave"));
        //        int off = attendance.Count(a => a.AttendanceStatus.Contains("Off"));
        //        int nh = attendance.Count(a => a.AttendanceStatus.Contains("NH"));

        //        using (var ms = new MemoryStream())
        //        {
        //            // 📄 Create PDF Document (A5 Format)
        //            var doc = new Document(PageSize.A5, 25f, 25f, 30f, 40f);
        //            PdfWriter.GetInstance(doc, ms);
        //            doc.Open();

        //            // 🎨 Colors & Fonts
        //            BaseColor primary = new BaseColor(14, 116, 144);
        //            BaseColor lightGray = new BaseColor(240, 240, 240);
        //            BaseColor lightBlue = new BaseColor(230, 240, 250);

        //            var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 13, primary);
        //            var headFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, BaseColor.BLACK);
        //            var normFont = FontFactory.GetFont(FontFactory.HELVETICA, 8, BaseColor.BLACK);
        //            var boldFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, BaseColor.BLACK);

        //            // === OUTER CONTAINER ===
        //            PdfPTable outer = new PdfPTable(1) { WidthPercentage = 100 };
        //            outer.DefaultCell.Border = Rectangle.BOX;
        //            outer.DefaultCell.BorderColor = primary;
        //            outer.DefaultCell.Padding = 8f;

        //            // === HEADER ===
        //            var header = new PdfPTable(2) { WidthPercentage = 100 };
        //            header.SetWidths(new float[] { 20, 80 });

        //            string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "images", "lhs_logo.png");
        //            Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
        //            if (logo != null) logo.ScaleAbsolute(45f, 45f);

        //            PdfPCell logoCell = logo != null
        //                ? new PdfPCell(logo) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT }
        //                : new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER };

        //            var compCell = new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS\nSalary Slip", titleFont))
        //            {
        //                Border = Rectangle.NO_BORDER,
        //                HorizontalAlignment = Element.ALIGN_RIGHT,
        //                VerticalAlignment = Element.ALIGN_MIDDLE
        //            };

        //            header.AddCell(logoCell);
        //            header.AddCell(compCell);
        //            outer.AddCell(new PdfPCell(header) { Border = Rectangle.NO_BORDER, PaddingBottom = 5f });

        //            // === EMPLOYEE DETAILS ===
        //            var info = new PdfPTable(2) { WidthPercentage = 100, SpacingAfter = 5f };
        //            info.DefaultCell.Border = Rectangle.NO_BORDER;

        //            void AddInfo(string l, string r)
        //            {
        //                info.AddCell(new Phrase(l, normFont));
        //                info.AddCell(new Phrase(r, normFont));
        //            }

        //            AddInfo($"Employee Name: {emp.EmpName}", $"Employee Code: {emp.EmpCode}");
        //            AddInfo($"Department: {deptName}", $"Designation: {emp.Designation}");
        //            AddInfo($"Month/Year: {month} {year}", $"Date of Joining: {emp.DOJ:dd-MMM-yyyy}");
        //            AddInfo($"Bank: {sal.BankName} ({sal.BankACNo})", $"IFSC: {sal.BankIFSC}");

        //            // 🧾 Add PF/ESI/UAN only if applicable
        //            if (emp.PFInd == true && !string.IsNullOrEmpty(emp.PFNo))
        //                AddInfo("PF Number: " + emp.PFNo, "UAN: " + (emp.UAN ?? "-"));
        //            if (emp.ESIInd == true && !string.IsNullOrEmpty(emp.ESINo))
        //                AddInfo("ESI Number: " + emp.ESINo, "");

        //            outer.AddCell(new PdfPCell(info) { Border = Rectangle.BOX, BorderColor = lightGray });

        //            // === SALARY DETAILS TABLE ===
        //            var salTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 6f };
        //            salTable.SetWidths(new float[] { 40, 20, 40, 20 });

        //            void AddHead(string t) => salTable.AddCell(new PdfPCell(new Phrase(t, headFont))
        //            { BackgroundColor = primary, HorizontalAlignment = Element.ALIGN_CENTER, Padding = 4f, BorderColor = BaseColor.WHITE });

        //            AddHead("Earnings"); AddHead("Amount");
        //            AddHead("Deductions"); AddHead("Amount");

        //            void AddRow(string e, decimal? ea, string d, decimal? da)
        //            {
        //                salTable.AddCell(new Phrase(e, normFont));
        //                salTable.AddCell(new Phrase(ea?.ToString("0.00") ?? "-", normFont));
        //                salTable.AddCell(new Phrase(d, normFont));
        //                salTable.AddCell(new Phrase(da?.ToString("0.00") ?? "-", normFont));
        //            }

        //            AddRow("Basic", sal.Basic, "PF (Employee)", sal.PF_Employee);
        //            AddRow("HRA", sal.HRA, "ESIC (Employee)", sal.ESIC_Employee);
        //            AddRow("DA", sal.DA, "TDS", sal.TDS);
        //            AddRow("Conveyance", sal.Conv_Allow, "Advance Deduction", sal.Deduction_Advance);
        //            AddRow("Education Allowance", sal.Edu_Allow, "Bonus Deduction", sal.Deduction_Bonus);
        //            AddRow("Special Allowance", sal.Spl_Allow, "Leave Deduction", sal.Deduction_Leave);
        //            AddRow("Bonus", sal.Earning_Bonus, "", 0);

        //            decimal totalEarn = sal.Total_Earning;
        //            decimal totalDed = sal.Total_Deduction;
        //            decimal netPay = sal.PaidAmt;

        //            salTable.AddCell(new PdfPCell(new Phrase("Total Earnings", boldFont)) { BackgroundColor = lightGray });
        //            salTable.AddCell(new PdfPCell(new Phrase(totalEarn.ToString("0.00"), boldFont)) { BackgroundColor = lightGray });
        //            salTable.AddCell(new PdfPCell(new Phrase("Total Deductions", boldFont)) { BackgroundColor = lightGray });
        //            salTable.AddCell(new PdfPCell(new Phrase(totalDed.ToString("0.00"), boldFont)) { BackgroundColor = lightGray });

        //            outer.AddCell(new PdfPCell(salTable) { Border = Rectangle.BOX, BorderColor = lightGray });

        //            // === ATTENDANCE SUMMARY ===
        //            var att = new PdfPTable(6) { WidthPercentage = 100, SpacingBefore = 4f };
        //            att.SetWidths(new float[] { 16, 16, 16, 16, 16, 16 });

        //            void AddAtt(string l, string v)
        //            {
        //                att.AddCell(new PdfPCell(new Phrase(l, normFont)) { BackgroundColor = lightBlue, BorderColor = lightGray });
        //                att.AddCell(new PdfPCell(new Phrase(v, normFont)) { BorderColor = lightGray });
        //            }

        //            AddAtt("Working Days", totalDays.ToString());
        //            AddAtt("Present", present.ToString());
        //            AddAtt("Absent", absent.ToString());
        //            AddAtt("Leave", leave.ToString());
        //            AddAtt("Off", off.ToString());
        //            AddAtt("NH", nh.ToString());
        //            outer.AddCell(new PdfPCell(att) { Border = Rectangle.BOX, BorderColor = lightGray });

        //            // === LEAVE SUMMARY ===
        //            var leaveTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 4f };
        //            leaveTable.SetWidths(new float[] { 25, 25, 25, 25 });
        //            leaveTable.AddCell(new Phrase("Total Remaining", normFont));
        //            leaveTable.AddCell(new Phrase(totalRemaining.ToString("0.0"), normFont));
        //            leaveTable.AddCell(new Phrase("Paid Leave", normFont));
        //            leaveTable.AddCell(new Phrase(remainingPaid.ToString("0.0"), normFont));
        //            leaveTable.AddCell(new Phrase("Casual Leave", normFont));
        //            leaveTable.AddCell(new Phrase(remainingCasual.ToString("0.0"), normFont));
        //            leaveTable.AddCell(new Phrase("Festival Leave", normFont));
        //            leaveTable.AddCell(new Phrase(remainingFestival.ToString("0.0"), normFont));
        //            outer.AddCell(new PdfPCell(leaveTable) { Border = Rectangle.BOX, BorderColor = lightGray });

        //            // === NET PAY ===
        //            var net = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 6f };
        //            net.SetWidths(new float[] { 70, 30 });
        //            net.AddCell(new PdfPCell(new Phrase("Net Pay (in words): " + NumberToWords((int)netPay).ToUpper() + " ONLY", boldFont))
        //            { Border = Rectangle.NO_BORDER });
        //            net.AddCell(new PdfPCell(new Phrase("₹ " + netPay.ToString("0.00"), boldFont))
        //            { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });
        //            outer.AddCell(new PdfPCell(net) { Border = Rectangle.BOX, BorderColor = primary, BackgroundColor = new BaseColor(240, 250, 240) });

        //            // === DECLARATION ===
        //            outer.AddCell(new PdfPCell(new Phrase("This is a system-generated payslip and does not require signature.", FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 7)))
        //            {
        //                Border = Rectangle.NO_BORDER,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                PaddingTop = 4f
        //            });

        //            doc.Add(outer);

        //            // === FOOTER ===
        //            PdfPTable footer = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 5f };
        //            footer.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS | support@lhsindia.com | +91-943130XXXX | www.lhsindia.com",
        //                FontFactory.GetFont(FontFactory.HELVETICA, 7, BaseColor.WHITE)))
        //            {
        //                BackgroundColor = primary,
        //                HorizontalAlignment = Element.ALIGN_CENTER,
        //                Border = Rectangle.NO_BORDER,
        //                Padding = 5f
        //            });
        //            doc.Add(footer);

        //            doc.Close();
        //            return File(ms.ToArray(), "application/pdf", $"{emp.EmpCode}_{month}_{year}_SalarySlip.pdf");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest($"Error: {ex.Message}");
        //    }
        //}




        //[HttpGet("ExportSalarySlipPdf")]
        //public async Task<IActionResult> ExportSalarySlipPdf(string empCode, string month, int year)
        //{
        //    try
        //    {
        //        // ✅ 1️⃣ Get Employee Info
        //        var emp = await _context.Employees.FirstOrDefaultAsync(e => e.EmpCode == empCode);
        //        if (emp == null) return NotFound("Employee not found.");

        //        // ✅ 2️⃣ Get Salary Info
        //        var sal = await _context.EmployeeSalaries
        //            .FirstOrDefaultAsync(s => s.EmpCode == empCode && s.SalMonth == month && s.SalYear == year);

        //        if (sal == null) return NotFound($"Salary record not found for {month} {year}.");

        //        // ✅ 3️⃣ Get Leave Summary
        //        var leaveTxn = await _context.EmployeeLeaveTransactions
        //            .Where(l => l.EmpCode == empCode && l.IsActive)
        //            .OrderByDescending(l => l.CreatedDate)
        //            .FirstOrDefaultAsync();

        //        decimal remainingPaid = leaveTxn?.RemainingPaidLeave ?? 0;
        //        decimal remainingCasual = leaveTxn?.RemainingCasualLeave ?? 0;
        //        decimal remainingFestival = leaveTxn?.RemainingFestivalLeave ?? 0;
        //        decimal totalRemaining = leaveTxn?.TotalRemainingLeave ?? 0;

        //        // ✅ 4️⃣ Attendance Summary
        //        int monthNumber = DateTime.ParseExact(month, "MMMM", CultureInfo.InvariantCulture).Month;
        //        var attendance = await _context.EmployeeAttendanceDaily
        //            .Where(a => a.EmpCode == empCode &&
        //                        a.AttendanceDate.Month == monthNumber &&
        //                        a.AttendanceDate.Year == year)
        //            .ToListAsync();

        //        int totalDays = DateTime.DaysInMonth(year, monthNumber);
        //        int present = attendance.Count(a => a.AttendanceStatus == "Present");
        //        int absent = attendance.Count(a => a.AttendanceStatus == "Absent");
        //        int leave = attendance.Count(a => a.AttendanceStatus.Contains("Leave"));
        //        int off = attendance.Count(a => a.AttendanceStatus.Contains("Off"));
        //        int nh = attendance.Count(a => a.AttendanceStatus.Contains("NH/A")) + attendance.Count(a => a.AttendanceStatus.Contains("NH/P"));

        //        // ✅ 5️⃣ Create PDF
        //        using (var ms = new MemoryStream())
        //        {
        //            var doc = new Document(PageSize.A4, 36f, 36f, 40f, 50f);
        //            PdfWriter.GetInstance(doc, ms);
        //            doc.Open();

        //            // === HEADER ===
        //            var header = new PdfPTable(2) { WidthPercentage = 100 };
        //            header.SetWidths(new float[] { 20f, 80f });

        //            string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "images", "lhs_logo.png");
        //            Image logo = System.IO.File.Exists(logoPath) ? Image.GetInstance(logoPath) : null;
        //            if (logo != null) logo.ScaleAbsolute(50f, 50f);

        //            PdfPCell logoCell;
        //            if (logo != null)
        //            {
        //                logoCell = new PdfPCell(logo) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_LEFT };
        //            }
        //            else
        //            {
        //                logoCell = new PdfPCell(new Phrase("")) { Border = Rectangle.NO_BORDER };
        //            }

        //            header.AddCell(logoCell);

        //            header.AddCell(new PdfPCell(new Phrase("LIVELIHOOD SYSTEMS\nSalary Slip", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, new BaseColor(14, 116, 144))))
        //            {
        //                Border = Rectangle.NO_BORDER,
        //                HorizontalAlignment = Element.ALIGN_RIGHT,
        //                VerticalAlignment = Element.ALIGN_MIDDLE
        //            });
        //            doc.Add(header);

        //            // === EMPLOYEE DETAILS ===
        //            var info = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 10f, SpacingAfter = 10f };
        //            void AddInfo(string l, string r)
        //            {
        //                info.AddCell(new PdfPCell(new Phrase(l, FontFactory.GetFont(FontFactory.HELVETICA, 9f))) { Border = Rectangle.NO_BORDER });
        //                info.AddCell(new PdfPCell(new Phrase(r, FontFactory.GetFont(FontFactory.HELVETICA, 9f))) { Border = Rectangle.NO_BORDER });
        //            }
        //            var deptName = await _context.Departments
        //                .Where(d => d.Id == emp.DeptId)
        //                .Select(d => d.DeptName)
        //                .FirstOrDefaultAsync() ?? "-";
        //            AddInfo($"Employee Name: {emp.EmpName}", $"Employee Code: {emp.EmpCode}");
        //            AddInfo($"Department: {deptName}", $"Designation: {emp.Designation}");
        //            AddInfo($"Month/Year: {month} {year}", $"Bank: {sal.BankName} ({sal.BankACNo})");
        //            AddInfo($"Date of Joining: {emp.DOJ:dd-MMM-yyyy}", $"IFSC: {sal.BankIFSC}");
        //            doc.Add(info);

        //            // === SALARY TABLE ===
        //            var table = new PdfPTable(4) { WidthPercentage = 100, SpacingAfter = 10f };
        //            table.SetWidths(new float[] { 40, 20, 40, 20 });

        //            BaseColor headColor = new BaseColor(14, 116, 144);
        //            var hFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, BaseColor.WHITE);
        //            var nFont = FontFactory.GetFont(FontFactory.HELVETICA, 9);

        //            void AddHeader(string h)
        //            {
        //                table.AddCell(new PdfPCell(new Phrase(h, hFont))
        //                { BackgroundColor = headColor, Padding = 5f, HorizontalAlignment = Element.ALIGN_CENTER });
        //            }
        //            AddHeader("Earnings"); AddHeader("Amount");
        //            AddHeader("Deductions"); AddHeader("Amount");

        //            void AddRow(string e, decimal? ea, string d, decimal? da)
        //            {
        //                table.AddCell(new Phrase(e, nFont));
        //                table.AddCell(new Phrase(ea?.ToString("0.00") ?? "-", nFont));
        //                table.AddCell(new Phrase(d, nFont));
        //                table.AddCell(new Phrase(da?.ToString("0.00") ?? "-", nFont));
        //            }

        //            AddRow("Basic", sal.Basic, "PF (Employee)", sal.PF_Employee);
        //            AddRow("HRA", sal.HRA, "ESIC (Employee)", sal.ESIC_Employee);
        //            AddRow("DA", sal.DA, "TDS", sal.TDS);
        //            AddRow("Conveyance", sal.Conv_Allow, "Advance Deduction", sal.Deduction_Advance);
        //            AddRow("Education Allowance", sal.Edu_Allow, "Bonus Deduction", sal.Deduction_Bonus);
        //            AddRow("Special Allowance", sal.Spl_Allow, "Leave Deduction", sal.Deduction_Leave);
        //            AddRow("Bonus", sal.Earning_Bonus, "", 0);

        //            decimal totalEarn = sal.Total_Earning;
        //            decimal totalDed = sal.Total_Deduction;
        //            decimal netPay = sal.PaidAmt;

        //            table.AddCell(new PdfPCell(new Phrase("Total Earnings", hFont)) { Colspan = 1, BackgroundColor = BaseColor.LIGHT_GRAY });
        //            table.AddCell(new PdfPCell(new Phrase(totalEarn.ToString("0.00"), hFont)) { BackgroundColor = BaseColor.LIGHT_GRAY });
        //            table.AddCell(new PdfPCell(new Phrase("Total Deductions", hFont)) { BackgroundColor = BaseColor.LIGHT_GRAY });
        //            table.AddCell(new PdfPCell(new Phrase(totalDed.ToString("0.00"), hFont)) { BackgroundColor = BaseColor.LIGHT_GRAY });
        //            doc.Add(table);

        //            // === ATTENDANCE SUMMARY ===
        //            var attTable = new PdfPTable(6) { WidthPercentage = 100, SpacingAfter = 8f };
        //            attTable.SetWidths(new float[] { 20, 20, 20, 20, 20, 20 });
        //            BaseColor attColor = new BaseColor(220, 235, 245);
        //            attTable.AddCell(new PdfPCell(new Phrase("Working Days", nFont)) { BackgroundColor = attColor });
        //            attTable.AddCell(new PdfPCell(new Phrase(totalDays.ToString(), nFont)));
        //            attTable.AddCell(new PdfPCell(new Phrase("Present", nFont)) { BackgroundColor = attColor });
        //            attTable.AddCell(new PdfPCell(new Phrase(present.ToString(), nFont)));
        //            attTable.AddCell(new PdfPCell(new Phrase("Absent", nFont)) { BackgroundColor = attColor });
        //            attTable.AddCell(new PdfPCell(new Phrase(absent.ToString(), nFont)));

        //            attTable.AddCell(new PdfPCell(new Phrase("Leave", nFont)) { BackgroundColor = attColor });
        //            attTable.AddCell(new PdfPCell(new Phrase(leave.ToString(), nFont)));
        //            attTable.AddCell(new PdfPCell(new Phrase("Off", nFont)) { BackgroundColor = attColor });
        //            attTable.AddCell(new PdfPCell(new Phrase(off.ToString(), nFont)));
        //            attTable.AddCell(new PdfPCell(new Phrase("NH", nFont)) { BackgroundColor = attColor });
        //            attTable.AddCell(new PdfPCell(new Phrase(nh.ToString(), nFont)));
        //            doc.Add(attTable);

        //            // === LEAVE SUMMARY ===
        //            var leaveTable = new PdfPTable(4) { WidthPercentage = 100, SpacingAfter = 8f };
        //            leaveTable.SetWidths(new float[] { 25, 25, 25, 25 });
        //            leaveTable.AddCell(new Phrase("Total Remaining", nFont));
        //            leaveTable.AddCell(new Phrase(totalRemaining.ToString("0.0"), nFont));
        //            leaveTable.AddCell(new Phrase("Paid Leave", nFont));
        //            leaveTable.AddCell(new Phrase(remainingPaid.ToString("0.0"), nFont));
        //            leaveTable.AddCell(new Phrase("Casual Leave", nFont));
        //            leaveTable.AddCell(new Phrase(remainingCasual.ToString("0.0"), nFont));
        //            leaveTable.AddCell(new Phrase("Festival Leave", nFont));
        //            leaveTable.AddCell(new Phrase(remainingFestival.ToString("0.0"), nFont));
        //            doc.Add(leaveTable);

        //            // === NET PAY ===
        //            var netTable = new PdfPTable(2) { WidthPercentage = 100, SpacingAfter = 10f };
        //            netTable.SetWidths(new float[] { 70, 30 });
        //            netTable.AddCell(new PdfPCell(new Phrase("Net Pay (in words): " + NumberToWords((int)netPay) + " only", nFont)) { Border = Rectangle.NO_BORDER });
        //            netTable.AddCell(new PdfPCell(new Phrase("₹ " + netPay.ToString("0.00"), hFont))
        //            { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT });
        //            doc.Add(netTable);

        //            // === DECLARATION ===
        //            doc.Add(new Paragraph("This is a system-generated payslip and does not require a signature.",
        //                FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 8))
        //            { Alignment = Element.ALIGN_CENTER, SpacingBefore = 10f });

        //            // === FOOTER ===
        //            var addr = new Paragraph("LIVELIHOOD SYSTEMS | NO-12, Ranapratap Path, Behind ICICI Bank, Kadma, Jamshedpur\nEmail: support@lhsindia.com | www.lhsindia.com | +91-943130XXXX",
        //                FontFactory.GetFont(FontFactory.HELVETICA, 8))
        //            { Alignment = Element.ALIGN_CENTER, SpacingBefore = 10f };
        //            doc.Add(addr);

        //            doc.Close();
        //            string fileName = $"{emp.EmpCode}_{month}_{year}_SalarySlip.pdf";
        //            return File(ms.ToArray(), "application/pdf", fileName);
        //        }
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






    }
}
