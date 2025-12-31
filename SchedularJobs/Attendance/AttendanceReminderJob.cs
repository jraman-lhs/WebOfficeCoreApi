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

            var employees = await _context.Employees
                .Where(u => u.IsActive == true)
                .ToListAsync();

            // Get all attendance of current month
            var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);

            var monthlyAttendance = await _context.EmployeeAttendanceDaily
                .Where(a => a.AttendanceDate.Date >= firstDayOfMonth && a.AttendanceDate.Date <= lastDayOfMonth && a.IsActive)
                .ToListAsync();

            foreach (var emp in employees)
            {
                //var shift = Shifts.FirstOrDefault(s => s.Name == monthlyAttendance.shiftName) ?? Shifts.First();          
                var attToday = monthlyAttendance
                    .FirstOrDefault(a => a.EmpId == emp.Id && a.AttendanceDate.Date == today && a.IsActive);

                var lastPresentShift = monthlyAttendance
                  .FirstOrDefault(a => a.EmpId == emp.Id && a.AttendanceDate.Date == today && a.AttendanceStatus == "Present");

                string shiftName;

                // Case 1: Today attendance exists & shift is present
                if (!string.IsNullOrWhiteSpace(lastPresentShift?.Shift))
                {
                    shiftName = attToday.Shift;
                }
                else
                {
                    // Case 2: Get last known shift from previous attendance
                    shiftName = monthlyAttendance
                        .Where(a => a.EmpId == emp.Id && !string.IsNullOrWhiteSpace(a.Shift))
                        .OrderByDescending(a => a.AttendanceDate)
                        .Select(a => a.Shift)
                        .FirstOrDefault();
                }

                // Case 3: Absolute fallback
                shiftName ??= "Shift-G";
           
                var shift = Shifts.FirstOrDefault(s => s.Name == shiftName) ?? Shifts.First();

                DateTime shiftEndTime;
                if (shift.End < shift.Start) // overnight
                    shiftEndTime = today.AddDays(1).Add(shift.End);
                else
                    shiftEndTime = today.Add(shift.End);

                if (DateTime.UtcNow < shiftEndTime)
                    continue;

                // Today attendance
                //var attToday = monthlyAttendance.FirstOrDefault(a => a.EmpId == emp.Id && a.AttendanceDate.Date == today);
                bool notSubmitted = attToday == null;
                bool missingInOut = attToday != null && (string.IsNullOrEmpty(attToday.InTime) || string.IsNullOrEmpty(attToday.OutTime));

                if (notSubmitted || missingInOut)
                {
                    var admins = await _userManager.GetUsersInRoleAsync("Admin");
                    var adminEmails = admins.Select(a => a.Email).ToList();

                    // Employee monthly attendance
                    var empMonthlyAttendance = monthlyAttendance
                        .Where(a => a.EmpId == emp.Id)
                        .ToList();

                    var body = ApplicationTemplateBuilder.BuildMonthlyAttendanceEmail(
                        emp.EmpName,
                        "",
                        today,
                        shift.ShowName,
                        empMonthlyAttendance
                    );

                    await _emailService.SendSchedularEmailWithAttachments(new MailRequestScheduler
                    {
                        To = new List<string> { emp.Email },
                        Cc = null,
                        Subject = $"LHS || Attendance Alert - {today:dd-MMM-yyyy}",
                        Emailbody = body
                    });
                }
            }
        }

    }

}
