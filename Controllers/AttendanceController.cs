using iTextSharp.text.pdf;
using iTextSharp.text;
using LHS_WEB_API.Data;
using LHS_WEB_API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LHS_WEB_API.Models.ViewModel.ViewModel;
using System.Globalization;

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













    }
}
