using System.ComponentModel.DataAnnotations;

namespace DocumentUploadApp.Models.Domain
{
    public class UserSubmission
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        [EmailAddress]
        public string EmailAddress { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string TransactionNumber { get; set; } = string.Empty;

        public DateTime SubmittedOn { get; set; } = DateTime.UtcNow;

        public ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}