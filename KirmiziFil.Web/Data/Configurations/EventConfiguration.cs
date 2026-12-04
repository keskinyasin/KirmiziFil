using KirmiziFil.Web.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.Web.Data.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.Property(e => e.Title).HasMaxLength(150).IsRequired();
        builder.Property(e => e.Slug).HasMaxLength(180).IsRequired();
        builder.Property(e => e.Category).HasMaxLength(40).IsRequired();
        builder.Property(e => e.Location).HasMaxLength(200);
        builder.Property(e => e.ImageUrl).HasMaxLength(300);

        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.StartDate);
        builder.HasIndex(e => e.Category);

        builder.HasData(SeedData.Events);
    }
}
