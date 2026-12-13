using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class WorkshopSessionConfiguration : IEntityTypeConfiguration<WorkshopSession>
{
    public void Configure(EntityTypeBuilder<WorkshopSession> builder)
    {
        builder.HasIndex(s => s.StartDate);
        builder.Property(s => s.Topic).HasMaxLength(200);
        builder.Property(s => s.TopicEn).HasMaxLength(200);

        builder.HasData(SeedData.WorkshopSessions);
    }
}
