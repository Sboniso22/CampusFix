using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusFix.Infrastructure.Persistence.Configurations;

public sealed class CampusConfiguration : IEntityTypeConfiguration<Campus>
{
    public void Configure(EntityTypeBuilder<Campus> builder)
    {
        builder.ToTable("Campuses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("Locations");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.CampusId, x.Id });
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.HasOne(x => x.Campus)
            .WithMany(x => x.Locations)
            .HasForeignKey(x => x.CampusId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ParentLocation)
            .WithMany(x => x.Children)
            .HasForeignKey(x => new { x.CampusId, x.ParentLocationId })
            .HasPrincipalKey(x => new { x.CampusId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.CampusId, x.Name });
    }
}

public sealed class FaultCategoryConfiguration : IEntityTypeConfiguration<FaultCategory>
{
    public void Configure(EntityTypeBuilder<FaultCategory> builder)
    {
        builder.ToTable("FaultCategories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class FaultReportConfiguration : IEntityTypeConfiguration<FaultReport>
{
    public void Configure(EntityTypeBuilder<FaultReport> builder)
    {
        builder.ToTable("FaultReports");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reference).HasMaxLength(24).IsRequired();
        builder.HasIndex(x => x.Reference).IsUnique();
        builder.Property(x => x.ReporterId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.SubmittedAtUtc).IsRequired();
        builder.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
        builder.HasIndex(x => new { x.ReporterId, x.SubmittedAtUtc });
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Campus).WithMany().HasForeignKey(x => x.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Location)
            .WithMany()
            .HasForeignKey(x => new { x.CampusId, x.LocationId })
            .HasPrincipalKey(x => new { x.CampusId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.FaultCategory).WithMany().HasForeignKey(x => x.FaultCategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ReportStatusHistoryConfiguration : IEntityTypeConfiguration<ReportStatusHistory>
{
    public void Configure(EntityTypeBuilder<ReportStatusHistory> builder)
    {
        builder.ToTable("ReportStatusHistory");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChangedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(500);
        builder.HasIndex(x => new { x.FaultReportId, x.ChangedAtUtc });
        builder.HasOne(x => x.FaultReport).WithMany(x => x.StatusHistory).HasForeignKey(x => x.FaultReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(x => x.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
