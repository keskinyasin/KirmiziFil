using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class CashEntryConfiguration : IEntityTypeConfiguration<CashEntry>
{
    public void Configure(EntityTypeBuilder<CashEntry> builder)
    {
        builder.Property(e => e.Date).HasColumnType("date");
        builder.Property(e => e.Amount).HasPrecision(12, 2);
        builder.Property(e => e.Description).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Note).HasMaxLength(500);
        builder.Property(e => e.SheetHash).HasMaxLength(40);

        builder.HasOne(e => e.Category)
            .WithMany()
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => e.Date);
    }
}

public class CashCategoryConfiguration : IEntityTypeConfiguration<CashCategory>
{
    public void Configure(EntityTypeBuilder<CashCategory> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(60).IsRequired();
        builder.HasIndex(c => new { c.Type, c.SortOrder });
    }
}

public class CashPeriodConfiguration : IEntityTypeConfiguration<CashPeriod>
{
    public void Configure(EntityTypeBuilder<CashPeriod> builder)
    {
        builder.Property(p => p.StartDate).HasColumnType("date");
        builder.Property(p => p.EndDate).HasColumnType("date");
        builder.Property(p => p.OpeningOverride).HasPrecision(12, 2);
        builder.Property(p => p.CarryOver).HasPrecision(12, 2);
        builder.Property(p => p.Note).HasMaxLength(500);

        builder.HasMany(p => p.Shares)
            .WithOne()
            .HasForeignKey(s => s.PeriodId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.StartDate).IsUnique();
    }
}

public class CashPeriodShareConfiguration : IEntityTypeConfiguration<CashPeriodShare>
{
    public void Configure(EntityTypeBuilder<CashPeriodShare> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(60).IsRequired();
        builder.Property(s => s.IncomeShare).HasPrecision(6, 4);
        builder.Property(s => s.TipShare).HasPrecision(6, 4);
    }
}

public class CashShareholderConfiguration : IEntityTypeConfiguration<CashShareholder>
{
    public void Configure(EntityTypeBuilder<CashShareholder> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(60).IsRequired();
        builder.Property(s => s.IncomeShare).HasPrecision(6, 4);
        builder.Property(s => s.TipShare).HasPrecision(6, 4);
    }
}

public class CashSettingsConfiguration : IEntityTypeConfiguration<CashSettings>
{
    public void Configure(EntityTypeBuilder<CashSettings> builder)
    {
        builder.Property(s => s.DefaultCarryOver).HasPrecision(12, 2);
    }
}

public class CashLogConfiguration : IEntityTypeConfiguration<CashLog>
{
    public void Configure(EntityTypeBuilder<CashLog> builder)
    {
        builder.Property(l => l.Action).HasMaxLength(30).IsRequired();
        builder.Property(l => l.Summary).HasMaxLength(400).IsRequired();
        builder.HasIndex(l => l.CreatedAt);
        builder.HasIndex(l => l.PeriodId);
    }
}
