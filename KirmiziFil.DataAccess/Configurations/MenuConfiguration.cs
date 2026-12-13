using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class MenuCategoryConfiguration : IEntityTypeConfiguration<MenuCategory>
{
    public void Configure(EntityTypeBuilder<MenuCategory> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(60).IsRequired();
        builder.Property(c => c.Note).HasMaxLength(200);
        builder.Property(c => c.NameEn).HasMaxLength(60);
        builder.Property(c => c.NoteEn).HasMaxLength(200);
        builder.Property(c => c.Color).HasMaxLength(20).IsRequired();

        builder.HasMany(c => c.Items)
            .WithOne(i => i.Category)
            .HasForeignKey(i => i.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => c.SortOrder);
    }
}

public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.Property(i => i.Name).HasMaxLength(100).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(300);
        builder.Property(i => i.Ingredients).HasMaxLength(300);
        builder.Property(i => i.NameEn).HasMaxLength(100);
        builder.Property(i => i.DescriptionEn).HasMaxLength(300);
        builder.Property(i => i.IngredientsEn).HasMaxLength(300);
        builder.Property(i => i.Price).HasPrecision(8, 2);

        builder.HasIndex(i => new { i.CategoryId, i.SortOrder });
    }
}
