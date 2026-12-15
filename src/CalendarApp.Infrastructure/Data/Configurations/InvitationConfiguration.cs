namespace CalendarApp.Infrastructure.Data.Configurations;

using CalendarApp.Domain.Entities;
using CalendarApp.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Status)
            .IsRequired();

        builder.Property(i => i.SentAt)
            .IsRequired();

        builder.Property(i => i.Message)
            .HasMaxLength(500);

        builder.Property(i => i.InvitedByUserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasOne(i => i.Event)
            .WithMany(e => e.Invitations)
            .HasForeignKey(i => i.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict, not Cascade: SQL Server rejects a second cascade path to this table (user -> calendar/event -> row).
        // Deleting a user removes these rows explicitly (AdminUserService).
        builder.HasOne<ApplicationUser>()
            .WithMany(u => u.Invitations)
            .HasForeignKey(i => i.InvitedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<InvitationStatusLookup>()
            .WithMany()
            .HasForeignKey(i => i.Status)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.EventId, i.InvitedUserId })
            .IsUnique();

        builder.HasIndex(i => i.InvitedUserId);
        builder.HasIndex(i => new { i.InvitedUserId, i.Status });
        builder.HasIndex(i => i.InvitedByUserId);
    }
}
