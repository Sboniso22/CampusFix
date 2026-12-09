using CampusFix.Domain.Common;
using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampusFix.Infrastructure.Persistence;

public sealed class CampusFixDbContext(
    DbContextOptions<CampusFixDbContext> options,
    TimeProvider timeProvider) : IdentityDbContext<CampusFixUser>(options)
{
    public DbSet<Campus> Campuses => Set<Campus>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<FaultCategory> FaultCategories => Set<FaultCategory>();
    public DbSet<FaultReport> FaultReports => Set<FaultReport>();
    public DbSet<ReportStatusHistory> ReportStatusHistory => Set<ReportStatusHistory>();
    public DbSet<MaintenanceIssue> MaintenanceIssues => Set<MaintenanceIssue>();
    public DbSet<TriageReview> TriageReviews => Set<TriageReview>();
    public DbSet<MaintenanceIssueReportLink> MaintenanceIssueReportLinks => Set<MaintenanceIssueReportLink>();
    public DbSet<UnrelatedReportDecision> UnrelatedReportDecisions => Set<UnrelatedReportDecision>();
    public DbSet<IssueAssignmentHistory> IssueAssignmentHistory => Set<IssueAssignmentHistory>();
    public DbSet<IssuePriorityHistory> IssuePriorityHistory => Set<IssuePriorityHistory>();
    public DbSet<WorkActivity> WorkActivities => Set<WorkActivity>();
    public DbSet<CompletionSubmission> CompletionSubmissions => Set<CompletionSubmission>();
    public DbSet<CompletionVerification> CompletionVerifications => Set<CompletionVerification>();
    public DbSet<InAppNotification> InAppNotifications => Set<InAppNotification>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<decimal>().HavePrecision(18, 2);
        builder.Properties<DateTimeOffset>()
            .HaveConversion<UtcDateTimeOffsetConverter>()
            .HaveColumnType("datetimeoffset");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusFixDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAuditTimestamps()
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.UpdatedAtUtc = null;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(entity => entity.CreatedAtUtc).IsModified = false;
                entry.Entity.UpdatedAtUtc = now;
            }
        }
    }
}

public sealed class UtcDateTimeOffsetConverter()
    : ValueConverter<DateTimeOffset, DateTimeOffset>(
        value => value.ToUniversalTime(),
        value => value.ToUniversalTime());
