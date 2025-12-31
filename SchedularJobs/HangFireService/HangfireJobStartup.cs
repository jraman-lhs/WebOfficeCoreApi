using Hangfire;
using LHS_WEB_API.SchedularJobs.Attendance;
using LHS_WEB_API.SchedularJobs.DocumentExpiryJobs;

namespace LHS_WEB_API.SchedularJobs.HangFireService
{
    public class HangfireJobStartup : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            var istTimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");       
            RecurringJob.RemoveIfExists("Attendance-Reminder-MailTrigger");
            RecurringJob.RemoveIfExists("Document-Expiry-MailTrigger");
            RecurringJob.AddOrUpdate<DocumentExpiryJob>(
              "Document-Expiry-MailTrigger",
              job => job.CheckExpiredDocuments(),
              Cron.Daily(9), new RecurringJobOptions
              {
                  TimeZone = istTimeZone
              });

             RecurringJob.AddOrUpdate<AttendanceReminderJob>(
                "Attendance-Reminder-MailTrigger",
                job => job.CheckAttendanceNotSubmitted(),
                Cron.Daily(11), new RecurringJobOptions
                {
                    TimeZone = istTimeZone
                }
             //Cron.MinuteInterval(5) // test every 5 minutes
             //Cron.Weekly(DayOfWeek.Monday, 9) // runs every Monday at 09:00 AM
             );

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

}
