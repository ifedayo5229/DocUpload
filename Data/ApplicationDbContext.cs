using DocumentUploadApp.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace DocumentUploadApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<UserSubmission> UserSubmissions { get; set; }
        public DbSet<Document> Documents { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserSubmission>(entity =>
            {
                entity.HasIndex(e => e.TransactionNumber).IsUnique();
                entity.HasIndex(e => new { e.EmailAddress, e.TransactionNumber });
            });

            modelBuilder.Entity<Document>(entity =>
            {
                entity.HasOne(d => d.UserSubmission)
                      .WithMany(u => u.Documents)
                      .HasForeignKey(d => d.UserSubmissionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}