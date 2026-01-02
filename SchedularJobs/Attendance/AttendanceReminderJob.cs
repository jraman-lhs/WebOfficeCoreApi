using Hangfire;
using LHS_WEB_API.Data;
using LHS_WEB_API.Helper.EmailTemplates;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.SchedularJobs.Attendance
{
    public class AttendanceReminderJob
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly UserManager<ApplicationUser> _userManager;

        public AttendanceReminderJob(
            ApplicationDbContext context,
            IEmailService emailService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _emailService = emailService;
            _userManager = userManager;
        }


        [DisableConcurrentExecution(7200)]
        public async Task CheckAttendanceNotSubmitted()
        {
            var today = DateTime.UtcNow.Date;
            var checkUptoDate = today.AddDays(-1); // up to yesterday

            var monthStart = new DateTime(today.Year, today.Month, 1);

            var employees = await _context.Employees
                .Where(e => e.IsActive == true)
                .ToListAsync();

            var monthlyAttendance = await _context.EmployeeAttendanceDaily
                .Where(a => a.AttendanceDate.Date >= monthStart &&
                            a.AttendanceDate.Date <= checkUptoDate &&
                            a.IsActive)
                .ToListAsync();

            foreach (var emp in employees)
            {
                var empAttendance = monthlyAttendance
                    .Where(a => a.EmpId == emp.Id)
                    .ToList();

                bool hasMissingAttendance = false;

                // 🔹 Loop through each day of month till yesterday
                for (var date = monthStart; date <= checkUptoDate; date = date.AddDays(1))
                {
                    var dayAttendance = empAttendance
                        .FirstOrDefault(a => a.AttendanceDate.Date == date);

                    if ((dayAttendance == null ||
                        string.IsNullOrWhiteSpace(dayAttendance.InTime) ||
                        string.IsNullOrWhiteSpace(dayAttendance.OutTime) ) && dayAttendance.AttendanceStatus != "Off")
                    {
                        hasMissingAttendance = true;
                        break;
                    }
                }

                if (!hasMissingAttendance)
                    continue;

                // 🔹 Get last known shift
                var shiftName = empAttendance
                    .Where(a => !string.IsNullOrWhiteSpace(a.Shift) && a.AttendanceStatus == "Present")
                    .OrderByDescending(a => a.AttendanceDate)
                    .Select(a => a.Shift)
                    .FirstOrDefault()
                    ?? "Shift-G";

                var shift = Shifts.FirstOrDefault(s => s.Name == shiftName) ?? Shifts.First();

                var body = ApplicationTemplateBuilder.BuildMonthlyAttendanceEmail(
                    emp.EmpName,
                    "",
                    checkUptoDate,
                    shift.ShowName,
                    empAttendance
                );

                await _emailService.SendSchedularEmailWithAttachments(
                    new MailRequestScheduler
                    {
                        To = new List<string> { emp.Email },
                        Subject = $"LHS || Attendance Alert - {monthStart:dd-MMM} to {checkUptoDate:dd-MMM}",
                        Emailbody = body
                    });
            }
        }        
    }

}
