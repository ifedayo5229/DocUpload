using System.ComponentModel.DataAnnotations;

namespace DocumentUploadApp.Models.ViewModels
{
    public class RetrieveViewModel
    {
        [Required(ErrorMessage = "Email Address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string EmailAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Transaction Number is required.")]
        [Display(Name = "Transaction Number")]
        public string TransactionNumber { get; set; } = string.Empty;

        public string? FullName { get; set; }

        public DateTime? SubmittedOn { get; set; }

        public List<DocumentGridItem> Documents { get; set; } = new();

        public bool HasResults { get; set; }

        public string? ErrorMessage { get; set; }
    }

    public class DocumentGridItem
    {
        public int Id { get; set; }
        public string DocumentTitle { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public DateTime UploadedOn { get; set; }
    }
}