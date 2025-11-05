using Microsoft.AspNetCore.Identity.UI.Services;
using System.Threading.Tasks;

namespace Sybil_MargretERP.Data
{
    public class DummyEmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // Log the email for debugging (optional)
            System.Diagnostics.Debug.WriteLine($"Email would be sent to: {email}");
            System.Diagnostics.Debug.WriteLine($"Subject: {subject}");
            System.Diagnostics.Debug.WriteLine($"Message: {htmlMessage}");

            return Task.CompletedTask;
        }
    }
}