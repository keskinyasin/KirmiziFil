using KirmiziFil.Web.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.Web.Data.Configurations;

public class WorkshopSessionConfiguration : IEntityTypeConfiguration<WorkshopSession>
{
    public void Configure(EntityTypeBuilder<WorkshopSession> builder)
    {
        builder.HasIndex(s => s.StartDate);

        builder.HasData(SeedData.WorkshopSessions);
    }
}
