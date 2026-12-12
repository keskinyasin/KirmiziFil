using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KirmiziFil.DataAccess.Configurations;

public class MeetingConfiguration : IEntityTypeConfiguration<Meeting>
{
    public void Configure(EntityTypeBuilder<Meeting> builder)
    {
        builder.Property(m => m.Title).HasMaxLength(150).IsRequired();
        builder.Property(m => m.Location).HasMaxLength(150);
        builder.Property(m => m.Organization).HasMaxLength(150);
        builder.Property(m => m.Agenda).HasMaxLength(4000);

        builder.HasOne(m => m.Workshop).WithMany().HasForeignKey(m => m.WorkshopId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(m => m.Event).WithMany().HasForeignKey(m => m.EventId).OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(m => m.Participants).WithOne().HasForeignKey(p => p.MeetingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(m => m.Decisions).WithOne(d => d.Meeting).HasForeignKey(d => d.MeetingId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(m => m.StartsAt);
    }
}

public class MeetingParticipantConfiguration : IEntityTypeConfiguration<MeetingParticipant>
{
    public void Configure(EntityTypeBuilder<MeetingParticipant> builder)
    {
        builder.Property(p => p.Name).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Email).HasMaxLength(256);
        builder.Property(p => p.Role).HasMaxLength(100);
    }
}

public class MeetingDecisionConfiguration : IEntityTypeConfiguration<MeetingDecision>
{
    public void Configure(EntityTypeBuilder<MeetingDecision> builder)
    {
        builder.Property(d => d.Text).HasMaxLength(500).IsRequired();
        builder.Property(d => d.Owner).HasMaxLength(100);
        builder.Property(d => d.StatusNote).HasMaxLength(300);

        builder.HasIndex(d => new { d.Status, d.DueDate });
    }
}

public class MeetingTemplateConfiguration : IEntityTypeConfiguration<MeetingTemplate>
{
    public void Configure(EntityTypeBuilder<MeetingTemplate> builder)
    {
        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.Property(t => t.Title).HasMaxLength(150);
        builder.Property(t => t.Location).HasMaxLength(150);
        builder.Property(t => t.Agenda).HasMaxLength(4000);
        builder.Property(t => t.NotesOutline).HasMaxLength(4000);
    }
}
