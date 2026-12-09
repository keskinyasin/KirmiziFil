using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class ShareDraftConfiguration : IEntityTypeConfiguration<ShareDraft>
{
    public void Configure(EntityTypeBuilder<ShareDraft> builder)
    {
        builder.Property(d => d.Target).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(d => d.ImageLabel).HasMaxLength(100);
        builder.Property(d => d.ImageTitle).HasMaxLength(200);
        builder.Property(d => d.ImageDateLine).HasMaxLength(150);
        builder.Property(d => d.ImageLocation).HasMaxLength(150);
        builder.Property(d => d.ImageExtras).HasMaxLength(150);
        builder.Property(d => d.ImageSummary).HasMaxLength(500);
        builder.Property(d => d.InstagramCaption).HasMaxLength(2200);
        builder.Property(d => d.FacebookText).HasMaxLength(3000);
        builder.Property(d => d.XText).HasMaxLength(500);
        builder.Property(d => d.WhatsAppText).HasMaxLength(1000);
        builder.Property(d => d.ReviewNote).HasMaxLength(1000);
        builder.Property(d => d.ImageColor).HasMaxLength(20);
        builder.Property(d => d.TextAlign).HasMaxLength(10);

        // Her içerik için tek taslak
        builder.HasIndex(d => new { d.Target, d.ItemId }).IsUnique();
        builder.HasIndex(d => d.Status);
    }
}
