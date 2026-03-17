namespace DocumentUploadApp.Services
{
    public interface IEmailService
    {
        Task SendDocumentsAsync(string toEmail, string fullName, string transactionNumber, List<string> filePaths);
    }
}