using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class RepairRequestConfiguration : IEntityTypeConfiguration<RepairRequest>
{
    public void Configure(EntityTypeBuilder<RepairRequest> builder)
    {
        builder.Property(r => r.AdminNote).HasMaxLength(1000);
        builder.Property(r => r.FullName).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Email).HasMaxLength(150).IsRequired();
        builder.Property(r => r.Phone).HasMaxLength(20);
        builder.Property(r => r.ItemCategory).HasMaxLength(40).IsRequired();
        builder.Property(r => r.ItemName).HasMaxLength(100).IsRequired();
        builder.Property(r => r.ProblemDescription).HasMaxLength(1000).IsRequired();

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne(r => r.Event)
            .WithMany()
            .HasForeignKey(r => r.EventId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(r => r.Status);
        builder.HasIndex(r => r.CreatedAt);
    }
}
