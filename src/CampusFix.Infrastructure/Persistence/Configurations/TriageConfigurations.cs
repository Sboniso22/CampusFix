using CampusFix.Domain.Reporting;
using CampusFix.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusFix.Infrastructure.Persistence.Configurations;

public sealed class MaintenanceIssueConfiguration : IEntityTypeConfiguration<MaintenanceIssue>
{
    public void Configure(EntityTypeBuilder<MaintenanceIssue> builder)
    {
        builder.ToTable("MaintenanceIssues");
        builder.HasKey(issue => issue.Id);
        builder.Property(issue => issue.Reference).HasMaxLength(24).IsRequired();
        builder.HasIndex(issue => issue.Reference).IsUnique();
        builder.Property(issue => issue.Title).HasMaxLength(180).IsRequired();
        builder.Property(issue => issue.PriorityCode).HasMaxLength(32).IsRequired();
        builder.Property(issue => issue.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(issue => issue.CurrentAssigneeId).HasMaxLength(450);
        builder.Property(issue => issue.AssignedByUserId).HasMaxLength(450);
        builder.Property(issue => issue.ConcurrencyToken).IsConcurrencyToken();
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(issue => issue.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(issue => issue.CurrentAssigneeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(issue => issue.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TriageReviewConfiguration : IEntityTypeConfiguration<TriageReview>
{
    public void Configure(EntityTypeBuilder<TriageReview> builder)
    {
        builder.ToTable("TriageReviews");
        builder.HasKey(review => review.Id);
        builder.Property(review => review.Outcome).HasConversion<int>().IsRequired();
        builder.Property(review => review.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(review => review.ReviewerId).HasMaxLength(450).IsRequired();
        builder.HasIndex(review => new { review.FaultReportId, review.ReviewedAtUtc });
        builder.HasOne(review => review.FaultReport).WithMany(report => report.TriageReviews)
            .HasForeignKey(review => review.FaultReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(review => review.ReviewerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MaintenanceIssueReportLinkConfiguration : IEntityTypeConfiguration<MaintenanceIssueReportLink>
{
    public void Configure(EntityTypeBuilder<MaintenanceIssueReportLink> builder)
    {
        builder.ToTable("MaintenanceIssueReportLinks");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.LinkedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(link => link.Reason).HasMaxLength(1000).IsRequired();
        builder.HasIndex(link => link.FaultReportId).IsUnique();
        builder.HasIndex(link => link.MaintenanceIssueId);
        builder.HasOne(link => link.MaintenanceIssue).WithMany(issue => issue.Reports)
            .HasForeignKey(link => link.MaintenanceIssueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(link => link.FaultReport).WithMany(report => report.IssueLinks)
            .HasForeignKey(link => link.FaultReportId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(link => link.LinkedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class UnrelatedReportDecisionConfiguration : IEntityTypeConfiguration<UnrelatedReportDecision>
{
    public void Configure(EntityTypeBuilder<UnrelatedReportDecision> builder)
    {
        builder.ToTable("UnrelatedReportDecisions");
        builder.HasKey(decision => new { decision.ReportIdLow, decision.ReportIdHigh });
        builder.Property(decision => decision.ReviewerId).HasMaxLength(450).IsRequired();
        builder.Property(decision => decision.Reason).HasMaxLength(1000).IsRequired();
        builder.HasOne<FaultReport>().WithMany().HasForeignKey(decision => decision.ReportIdLow).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FaultReport>().WithMany().HasForeignKey(decision => decision.ReportIdHigh).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(decision => decision.ReviewerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class IssueAssignmentHistoryConfiguration : IEntityTypeConfiguration<IssueAssignmentHistory>
{
    public void Configure(EntityTypeBuilder<IssueAssignmentHistory> builder)
    {
        builder.ToTable("IssueAssignmentHistory");
        builder.HasKey(history => history.Id);
        builder.Property(history => history.PreviousTechnicianId).HasMaxLength(450);
        builder.Property(history => history.NewTechnicianId).HasMaxLength(450).IsRequired();
        builder.Property(history => history.AssignedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(history => history.Reason).HasMaxLength(1000).IsRequired();
        builder.HasIndex(history => new { history.MaintenanceIssueId, history.AssignedAtUtc });
        builder.HasOne(history => history.MaintenanceIssue).WithMany(issue => issue.AssignmentHistory)
            .HasForeignKey(history => history.MaintenanceIssueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(history => history.PreviousTechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(history => history.NewTechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(history => history.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class IssuePriorityHistoryConfiguration : IEntityTypeConfiguration<IssuePriorityHistory>
{
    public void Configure(EntityTypeBuilder<IssuePriorityHistory> builder)
    {
        builder.ToTable("IssuePriorityHistory");
        builder.HasKey(history => history.Id);
        builder.Property(history => history.PreviousPriorityCode).HasMaxLength(32);
        builder.Property(history => history.NewPriorityCode).HasMaxLength(32).IsRequired();
        builder.Property(history => history.ChangedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(history => history.Reason).HasMaxLength(1000).IsRequired();
        builder.HasIndex(history => new { history.MaintenanceIssueId, history.ChangedAtUtc });
        builder.HasOne(history => history.MaintenanceIssue).WithMany(issue => issue.PriorityHistory)
            .HasForeignKey(history => history.MaintenanceIssueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CampusFixUser>().WithMany().HasForeignKey(history => history.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
