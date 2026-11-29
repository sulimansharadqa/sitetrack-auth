using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using SiteTrack.Core.Service;
using System;
using System.Threading.Tasks;

namespace SiteTrack.Infra.Service
{
    public class MailKitEmailService(
        IConfiguration configuration,
        ILogger<MailKitEmailService> logger) : IEmailService
    {
        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                return;

            var host = configuration["SmtpSettings:Host"];
            var portValue = configuration["SmtpSettings:Port"];
            var username = configuration["SmtpSettings:Username"];
            var password = configuration["SmtpSettings:Password"];
            var fromEmail = configuration["SmtpSettings:FromEmail"];

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(fromEmail))
            {
                logger.LogWarning(
                    "SMTP settings are not configured (SmtpSettings:Host / FromEmail missing). Skipping email to {ToEmail}.",
                    toEmail);
                return;
            }

            var port = int.TryParse(portValue, out var parsedPort) ? parsedPort : 2525;

            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(fromEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            try
            {
                using var client = new SmtpClient();
                await client.ConnectAsync(host, port, SecureSocketOptions.Auto);

                if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
                {
                    await client.AuthenticateAsync(username, password);
                }

                await client.SendAsync(new MailKit.SendRequest(message));
                await client.DisconnectAsync(true);

                logger.LogInformation("Email '{Subject}' sent to {ToEmail}", subject, toEmail);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send email '{Subject}' to {ToEmail}", subject, toEmail);
            }
        }
    }
}
