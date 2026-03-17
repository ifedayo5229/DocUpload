using System.Net;
using System.Net.Mail;

namespace DocumentUploadApp.Services
{
    public class EmailSettings
    {
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public string SmtpUser { get; set; } = string.Empty;
        public string SmtpPass { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public bool EnableSsl { get; set; } = true;
    }

    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _settings = configuration.GetSection("EmailSettings").Get<EmailSettings>() ?? new EmailSettings();
            _logger = logger;
        }

        public async Task SendDocumentsAsync(string toEmail, string fullName, string transactionNumber, List<string> filePaths)
        {
            try
            {
                using var message = new MailMessage();
                message.From = new MailAddress(_settings.FromEmail, _settings.FromName);
                message.To.Add(new MailAddress(toEmail));
                message.Subject = string.Concat("Document Submission - Transaction #", transactionNumber);
                message.Body = string.Join("\r\n", new[]
                {
                    string.Concat("Dear ", fullName, ","),
                    string.Empty,
                    "Your documents have been successfully submitted.",
                    string.Concat("Transaction Number: ", transactionNumber),
                    string.Empty,
                    "Please find your uploaded documents attached.",
                    string.Empty,
                    "Regards,",
                    "Document Upload System"
                });
                message.IsBodyHtml = false;

                foreach (var filePath in filePaths)
                {
                    if (File.Exists(filePath))
                    {
                        message.Attachments.Add(new Attachment(filePath));
                    }
                }

                using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort);
                client.Credentials = new NetworkCredential(_settings.SmtpUser, _settings.SmtpPass);
                client.EnableSsl = _settings.EnableSsl;

                await client.SendMailAsync(message);
                _logger.LogInformation("Email sent successfully to {Email} for transaction {Transaction}", toEmail, transactionNumber);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email} for transaction {Transaction}", toEmail, transactionNumber);
                throw;
            }
        }
    }
}