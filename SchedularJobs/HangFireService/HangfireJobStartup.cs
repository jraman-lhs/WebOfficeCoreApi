using Hangfire;
using LHS_WEB_API.SchedularJobs.Attendance;
using LHS_WEB_API.SchedularJobs.DocumentExpiryJobs;

namespace LHS_WEB_API.SchedularJobs.HangFireService
{
    public class HangfireJobStartup : IHostedService
    {
        private readonly IConfiguration _configuration;

        public HangfireJobStartup(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public Task StartAsync(CancellationToken cancellationToken)
        {
            var istTimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");

            RecurringJob.RemoveIfExists("Attendance-Reminder-MailTrigger");
            RecurringJob.RemoveIfExists("Document-Expiry-MailTrigger");

            bool attendanceEnabled = _configuration.GetValue<bool>(
                "HangfireJobs:AttendanceReminderEnabled");

            bool documentExpiryEnabled = _configuration.GetValue<bool>(
                "HangfireJobs:DocumentExpiryEnabled");


            string attendanceCron =
          _configuration.GetValue<string>("HangfireJobs:AttendanceReminder:Cron");

            string docCron =
        _configuration.GetValue<string>("HangfireJobs:DocumentExpiry:Cron");

            if (documentExpiryEnabled && !string.IsNullOrEmpty(docCron))
            {
                RecurringJob.AddOrUpdate<DocumentExpiryJob>(
              "Document-Expiry-MailTrigger",
              job => job.CheckExpiredDocuments(),
               docCron,
                new RecurringJobOptions { TimeZone = istTimeZone }
                );
                //Cron.Daily(9), new RecurringJobOptions
                //{
                //    TimeZone = istTimeZone
                //});
            }
            else
            {
                RecurringJob.RemoveIfExists("Document-Expiry-MailTrigger");
            }

            if (attendanceEnabled && !string.IsNullOrEmpty(attendanceCron))
            {
                RecurringJob.AddOrUpdate<AttendanceReminderJob>(
                "Attendance-Reminder-MailTrigger",
                job => job.CheckAttendanceNotSubmitted(),
                 attendanceCron,
                new RecurringJobOptions { TimeZone = istTimeZone }
             //Cron.Daily(11), new RecurringJobOptions
             //{
             //    TimeZone = istTimeZone
             //}
             //Cron.MinuteInterval(5) // test every 5 minutes
             //Cron.Weekly(DayOfWeek.Monday, 9) // runs every Monday at 09:00 AM
             );
            }
            else
            {
                RecurringJob.RemoveIfExists("Document-Expiry-MailTrigger");
            }
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

}
