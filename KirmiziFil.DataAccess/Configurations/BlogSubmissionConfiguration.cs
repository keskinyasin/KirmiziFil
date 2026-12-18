using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class BlogSubmissionConfiguration : IEntityTypeConfiguration<BlogSubmission>
{
    public void Configure(EntityTypeBuilder<BlogSubmission> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Email).HasMaxLength(150).IsRequired();
        builder.Property(s => s.Title).HasMaxLength(150).IsRequired();
        builder.Property(s => s.Text).HasMaxLength(20000).IsRequired();
        builder.Property(s => s.PhotoPath).HasMaxLength(300);
        builder.Property(s => s.Language).HasMaxLength(5);
        builder.Property(s => s.AdminNote).HasMaxLength(1000);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(s => new { s.Status, s.CreatedAt });
        builder.HasIndex(s => s.BlogPostId);
    }
}
