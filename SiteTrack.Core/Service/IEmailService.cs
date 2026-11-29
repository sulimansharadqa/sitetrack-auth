using System.Threading.Tasks;

namespace SiteTrack.Core.Service
{
    public interface IEmailService
    {
        // FR-23: Sends an email notification via SMTP
        Task SendEmailAsync(string toEmail, string subject, string htmlBody);
    }
}
