using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
{
    public void Configure(EntityTypeBuilder<BlogPost> builder)
    {
        builder.Property(b => b.Title).HasMaxLength(200).IsRequired();
        builder.Property(b => b.DisplayTitle).HasMaxLength(210);
        builder.Property(b => b.Slug).HasMaxLength(220).IsRequired();
        builder.Property(b => b.Summary).HasMaxLength(500).IsRequired();
        builder.Property(b => b.Content).IsRequired();

        builder.Property(b => b.TitleEn).HasMaxLength(200);
        builder.Property(b => b.SummaryEn).HasMaxLength(500);
        builder.Property(b => b.Category).HasMaxLength(60).IsRequired();
        builder.Property(b => b.Author).HasMaxLength(100).IsRequired();
        builder.ConfigureCover();
        builder.ConfigureReview();

        builder.HasIndex(b => b.Slug).IsUnique();
        builder.HasIndex(b => b.PublishedAt);

        builder.HasData(SeedData.BlogPosts);
    }
}
