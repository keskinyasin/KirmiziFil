using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
{
    public void Configure(EntityTypeBuilder<BlogPost> builder)
    {
        builder.Property(b => b.Title).HasMaxLength(200).IsRequired();
        builder.Property(b => b.Slug).HasMaxLength(220).IsRequired();
        builder.Property(b => b.Summary).HasMaxLength(500).IsRequired();
        builder.Property(b => b.Content).IsRequired();
        builder.Property(b => b.Category).HasMaxLength(60).IsRequired();
        builder.Property(b => b.Author).HasMaxLength(100).IsRequired();
        builder.Property(b => b.ImageUrl).HasMaxLength(300);
        builder.Property(b => b.ReviewStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(BlogReviewStatus.Draft)
            .HasSentinel(BlogReviewStatus.Draft);
        builder.Property(b => b.ReviewNote).HasMaxLength(1000);

        builder.HasIndex(b => b.Slug).IsUnique();
        builder.HasIndex(b => b.PublishedAt);

        builder.HasData(SeedData.BlogPosts);
    }
}
