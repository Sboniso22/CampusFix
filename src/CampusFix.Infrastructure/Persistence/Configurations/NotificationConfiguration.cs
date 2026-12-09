using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusFix.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<InAppNotification>
{
    public void Configure(EntityTypeBuilder<InAppNotification> builder)
    {
        builder.ToTable("InAppNotifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RecipientId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Kind).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => new { x.RecipientId, x.ReadAtUtc, x.CreatedAtUtc });
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(x => x.RecipientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FaultReport>().WithMany().HasForeignKey(x => x.FaultReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MaintenanceIssue>().WithMany().HasForeignKey(x => x.MaintenanceIssueId).OnDelete(DeleteBehavior.Restrict);
    }
}
