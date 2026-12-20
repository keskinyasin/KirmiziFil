using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class WorkshopConfiguration : IEntityTypeConfiguration<Workshop>
{
    public void Configure(EntityTypeBuilder<Workshop> builder)
    {
        builder.Property(w => w.Title).HasMaxLength(150).IsRequired();
        builder.Property(w => w.DisplayTitle).HasMaxLength(160);
        builder.Property(w => w.Slug).HasMaxLength(180).IsRequired();
        builder.Property(w => w.Summary).HasMaxLength(300).IsRequired();
        builder.Property(w => w.Description).IsRequired();
        builder.Property(w => w.Instructor).HasMaxLength(100);
        builder.Property(w => w.Location).HasMaxLength(200);
        builder.Property(w => w.Price).HasPrecision(10, 2);
        builder.Property(w => w.DepositAmount).HasPrecision(10, 2);
        builder.Property(w => w.Level).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.AgeGroup).HasMaxLength(60);
        builder.Property(w => w.Prerequisites).HasMaxLength(500);
        builder.Property(w => w.PricingNote).HasMaxLength(200);

        builder.Property(w => w.TitleEn).HasMaxLength(150);
        builder.Property(w => w.SummaryEn).HasMaxLength(300);
        builder.Property(w => w.LocationEn).HasMaxLength(200);
        builder.Property(w => w.AgeGroupEn).HasMaxLength(60);
        builder.Property(w => w.PrerequisitesEn).HasMaxLength(500);
        builder.Property(w => w.PricingNoteEn).HasMaxLength(200);
        builder.ConfigureCover();
        builder.ConfigureActivity();
        builder.ConfigureReview();

        builder.HasIndex(w => w.Slug).IsUnique();
        builder.HasIndex(w => w.Kind);

        builder.HasMany(w => w.Sessions)
            .WithOne(s => s.Workshop)
            .HasForeignKey(s => s.WorkshopId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(w => w.Registrations)
            .WithOne(r => r.Workshop)
            .HasForeignKey(r => r.WorkshopId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasData(SeedData.Workshops);
    }
}
