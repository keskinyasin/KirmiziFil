using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public static class ReviewableConfigurationExtensions
{
    /// <summary>Onay akışı alanlarının ortak ayarları.</summary>
    public static void ConfigureReview<T>(this EntityTypeBuilder<T> builder) where T : class, IReviewable
    {
        builder.Property(x => x.ReviewStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(ContentReviewStatus.Draft)
            .HasSentinel(ContentReviewStatus.Draft);

        builder.Property(x => x.ReviewNote).HasMaxLength(1000);
    }

    /// <summary>Asgari katılımcı ve iptal alanlarının ortak ayarları.</summary>
    public static void ConfigureActivity<T>(this EntityTypeBuilder<T> builder) where T : class, IActivity
    {
        builder.Property(x => x.CancellationMessage).HasMaxLength(2000);
    }

    /// <summary>Kapak görseli alanlarının ortak ayarları.</summary>
    public static void ConfigureCover<T>(this EntityTypeBuilder<T> builder) where T : class, IHasCoverImage
    {
        builder.Property(x => x.ImageUrl).HasMaxLength(300);
        builder.Property(x => x.ImageFocus).HasMaxLength(20);
    }
}
