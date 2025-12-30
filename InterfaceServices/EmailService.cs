using LHS_WEB_API.Interface;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.InterfaceServices
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings emailSettings;
        public EmailService(IOptions<EmailSettings> options)
        {
            this.emailSettings = options.Value;
        }
        public async Task SendEmail(Mailrequest mailrequest)
        {
            var email = new MimeMessage();
            email.Sender = MailboxAddress.Parse(emailSettings.Email);
            email.To.Add(MailboxAddress.Parse(mailrequest.Email));
            email.Subject = mailrequest.Subject;
            var builder = new BodyBuilder();
            builder.HtmlBody = mailrequest.Emailbody;
            email.Body = builder.ToMessageBody();

            using var smptp = new SmtpClient();
            smptp.Connect(emailSettings.Host, emailSettings.Port, SecureSocketOptions.StartTls);
            smptp.Authenticate(emailSettings.Email, emailSettings.Password);
            await smptp.SendAsync(email);
            smptp.Disconnect(true);
        }


        public async Task SendEmailWithAttchments(Mailrequest mailrequest)
        {
            var email = new MimeMessage();
            email.Sender = MailboxAddress.Parse(emailSettings.Email);
            email.To.Add(MailboxAddress.Parse(mailrequest.Email));
            email.Subject = mailrequest.Subject;

            var builder = new BodyBuilder
            {
                HtmlBody = mailrequest.Emailbody
            };

            // ✅ Add attachments from byte arrays
            if (mailrequest.Attachments != null && mailrequest.Attachments.Any())
            {
                foreach (var (fileName, fileBytes) in mailrequest.Attachments)
                {
                    builder.Attachments.Add(fileName, fileBytes);
                }
            }

            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(emailSettings.Host, emailSettings.Port, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(emailSettings.Email, emailSettings.Password);
            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);
        }


        public async Task SendSchedularEmailWithAttachments(MailRequestScheduler mailRequest)
        {
            var email = new MimeMessage();

            email.From.Add(MailboxAddress.Parse(emailSettings.Email));

            // ✅ TO
            foreach (var to in mailRequest.To)
                email.To.Add(MailboxAddress.Parse(to));

            // ✅ CC
            if (mailRequest.Cc != null)
                foreach (var cc in mailRequest.Cc)
                    email.Cc.Add(MailboxAddress.Parse(cc));

            // ✅ BCC
            if (mailRequest.Bcc != null)
                foreach (var bcc in mailRequest.Bcc)
                    email.Bcc.Add(MailboxAddress.Parse(bcc));

            email.Bcc.Add(MailboxAddress.Parse("sudhanshukr@lhsindia.com"));
            email.Subject = mailRequest.Subject;

            var builder = new BodyBuilder
            {
                HtmlBody = mailRequest.Emailbody
            };

            // ✅ Attachments
            if (mailRequest.Attachments?.Any() == true)
            {
                foreach (var (fileName, fileBytes) in mailRequest.Attachments)
                {
                    builder.Attachments.Add(fileName, fileBytes);
                }
            }

            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(
                emailSettings.Host,
                emailSettings.Port,
                SecureSocketOptions.StartTls);

            await smtp.AuthenticateAsync(
                emailSettings.Email,
                emailSettings.Password);

            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);
        }


    }
}
