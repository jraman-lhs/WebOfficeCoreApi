using static LHS_WEB_API.Models.ViewModel.ViewModel;

namespace LHS_WEB_API.Interface
{
    public interface IEmailService
    {
        Task SendEmail(Mailrequest mailrequest);
        Task SendEmailWithAttchments(Mailrequest mailrequest);
        Task SendSchedularEmailWithAttachments(MailRequestScheduler mailrequest);
    }
}
