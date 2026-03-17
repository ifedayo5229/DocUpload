using System.ComponentModel.DataAnnotations;

namespace DocumentUploadApp.Models.ViewModels
{
    public class UploadViewModel
    {
        [Required(ErrorMessage = "Full Name is required.")]
        [Display(Name = "Full Name")]
        [MaxLength(200)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email Address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        [MaxLength(200)]
        public string EmailAddress { get; set; } = string.Empty;

        public string? TransactionNumber { get; set; }

        public string? SuccessMessage { get; set; }

        public List<UploadedDocumentInfo> UploadedDocuments { get; set; } = new();

        public List<RecentSubmissionInfo> RecentSubmissions { get; set; } = new();
    }

    public class UploadedDocumentInfo
    {
        public int Id { get; set; }
        public string DocumentTitle { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public string StoredFileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSize { get; set; }
    }

    public class RecentSubmissionInfo
    {
        public string FullName { get; set; } = string.Empty;
        public string TransactionNumber { get; set; } = string.Empty;
        public DateTime SubmittedOn { get; set; }
        public int DocumentCount { get; set; }
        public long TotalSize { get; set; }
    }
}
