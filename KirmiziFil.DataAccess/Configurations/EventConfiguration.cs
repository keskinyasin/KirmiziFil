using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.Property(e => e.Title).HasMaxLength(150).IsRequired();
        builder.Property(e => e.DisplayTitle).HasMaxLength(160);
        builder.Property(e => e.Slug).HasMaxLength(180).IsRequired();
        builder.Property(e => e.Category).HasMaxLength(40).IsRequired();
        builder.Property(e => e.Summary).HasMaxLength(300).IsRequired();
        builder.Property(e => e.Location).HasMaxLength(200);

        builder.Property(e => e.TitleEn).HasMaxLength(150);
        builder.Property(e => e.SummaryEn).HasMaxLength(300);
        builder.Property(e => e.LocationEn).HasMaxLength(200);
        builder.Property(e => e.Price).HasPrecision(10, 2);
        builder.Property(e => e.DepositAmount).HasPrecision(10, 2);

        builder.Property(e => e.Participation)
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.ConfigureCover();
        builder.ConfigureActivity();
        builder.ConfigureReview();

        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.StartDate);
        builder.HasIndex(e => e.Category);

        builder.HasMany(e => e.Registrations)
            .WithOne(r => r.Event)
            .HasForeignKey(r => r.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasData(SeedData.Events);
    }
}
