using Hangfire;
using LHS_WEB_API.Data;
using LHS_WEB_API.Helper.EmailTemplates;
using LHS_WEB_API.Interface;
using LHS_WEB_API.Models.ViewModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static LHS_WEB_API.Models.TableModel.TableModel;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.SchedularJobs.DocumentExpiryJobs
{
    public class DocumentExpiryJob
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly UserManager<ApplicationUser> _userManager;
        public DocumentExpiryJob(
            ApplicationDbContext context,
            IEmailService emailService,
             UserManager<ApplicationUser> userManager
            )
        {
            _context = context;
            _emailService = emailService;
            _userManager = userManager;
        }

        [DisableConcurrentExecution(7200)]
        public async Task CheckExpiredDocuments()
        {
            var today = DateTime.UtcNow.Date;
            // await TestHangfireEmail();
            var documents = await _context.EmployeeDocuments
                .Include(x => x.DocumentMasters)
                .Include(x => x.Employee)
                .Where(x =>
                    x.DocumentMasters.HasExpiry == true && x.DocumentMasters.IsActive == true && x.IsActive == true && x.Employee.IsActive == true &&
                    x.ExpiryDate != null)
                .ToListAsync();

            foreach (var doc in documents)
            {
                var reminderDate =
                    doc.ExpiryDate.Value.AddDays(
                        -(double)(doc.DocumentMasters.ReminderBeforeDays ?? 0));

                var graceEndDate =
                    doc.ExpiryDate.Value.AddDays(
                        (double)(doc.DocumentMasters.GracePeriodDays ?? 0));

                // 🔔 REMINDER MAIL
                if (today >= reminderDate &&
                    today < doc.ExpiryDate )
                {
                    await SendMail(doc, "Reminder");
                    doc.DocumentMasters.IsReminderMailSent = true;
                    doc.DocumentMasters.ReminderMailSentDate = DateTime.Now;
                }

                // ❌ EXPIRED MAIL
                if (today > doc.ExpiryDate &&
                    today <= graceEndDate)
                {
                    await SendMail(doc, "Expired");                 
                    doc.DocumentMasters.IsExpiredMailSent = true;
                    doc.DocumentMasters.ExpiredMailSentDate = DateTime.Now;
                }
            }
            await _context.SaveChangesAsync();
        }

        private async Task SendMail(EmployeeDocument doc, string type)
        {

            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            var adminEmails = admins
                              .Where(u => u.IsActive && !u.IsDeleted)
                              .Select(u => u.Email)
                              .ToList();

            var body = ApplicationTemplateBuilder
                .BuildDocumentExpiryEmail(
                    doc.Employee.EmpName,
                    doc.DocumentMasters.DocumentName,
                    doc.ExpiryDate.Value,
                    type);

            await _emailService.SendSchedularEmailWithAttachments(new MailRequestScheduler
            {
                To = new List<string> { doc.Employee.Email },
                //Cc = adminEmails,
                Cc = new List<string> { "dinesh@lhsindia.com" },
                Subject = $"Document {type} - {doc.DocumentMasters.DocumentName}",
                Emailbody = body,
                Attachments = null // add PDF if needed
            });
        }

        public async Task TestHangfireEmail()
        {
            var body = @"
            <html>
                <body>
                    <h3>Hangfire Test Email</h3>
                    <p>This is a test email sent by Hangfire.</p>
                    <p><strong>Time:</strong> " + DateTime.Now + @"</p>
                </body>
            </html>";

            await _emailService.SendSchedularEmailWithAttachments(new MailRequestScheduler
            {
                To = new List<string> { "dinesh@lhsindia.com" }, // 🔴 HARD-CODED
                Cc = new List<string> { "sudhanshukr@lhsindia.com" },     // optional
                Subject = "Hangfire Email Test",
                Emailbody = body,
                Attachments = null
            });
        }

    }
}
