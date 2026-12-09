using CampusFix.Domain.Reporting;

namespace CampusFix.UnitTests;

public sealed class TechnicianWorkflowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void WorkLifecycle_PreservesActivitiesAndMovesThroughValidStates()
    {
        var issue = CreateAssignedIssue();

        issue.StartWork("tech-1", Now);
        issue.RecordProgress("Inspection complete.", "tech-1", Now.AddMinutes(1));
        issue.BlockWork("Part unavailable.", "tech-1", Now.AddMinutes(2));
        Assert.Equal(MaintenanceWorkStatus.Blocked, issue.WorkStatus);
        issue.ResumeWork("Part received.", "tech-1", Now.AddMinutes(3));
        var first = issue.SubmitCompletion("Replaced the part.", "Tested operation.", "", "tech-1", Now.AddMinutes(4));

        issue.VerifyCompletion(first, CompletionVerificationOutcome.ReturnedForWork,
            "Please repeat the test.", "reviewer-1", Now.AddMinutes(5));
        Assert.Equal(MaintenanceWorkStatus.InProgress, issue.WorkStatus);

        var second = issue.SubmitCompletion("Repeated repair check.", "Passed repeated test.", "", "tech-1", Now.AddMinutes(6));
        issue.VerifyCompletion(second, CompletionVerificationOutcome.Approved,
            "Checked and approved.", "reviewer-1", Now.AddMinutes(7));

        Assert.Equal(MaintenanceWorkStatus.Completed, issue.WorkStatus);
        Assert.Equal(8, issue.WorkActivities.Count);
        Assert.Equal(new[]
        {
            WorkActivityType.WorkStarted, WorkActivityType.ProgressUpdated, WorkActivityType.WorkBlocked,
            WorkActivityType.WorkResumed, WorkActivityType.CompletionSubmitted, WorkActivityType.CompletionReturned,
            WorkActivityType.CompletionSubmitted, WorkActivityType.VerificationApproved
        }, issue.WorkActivities.Select(activity => activity.Type));
        Assert.All(issue.WorkActivities, activity => Assert.Equal(TimeSpan.Zero, activity.OccurredAtUtc.Offset));
    }

    [Fact]
    public void Workflow_RejectsInvalidTransitionsAndSelfVerificationWithoutChangingState()
    {
        var issue = CreateAssignedIssue();
        Assert.Throws<InvalidOperationException>(() => issue.BlockWork("No access.", "tech-1", Now));
        Assert.Equal(MaintenanceWorkStatus.Assigned, issue.WorkStatus);

        issue.StartWork("tech-1", Now);
        var completion = issue.SubmitCompletion("Repaired fitting.", "Tested successfully.", "", "tech-1", Now.AddMinutes(1));
        Assert.Throws<InvalidOperationException>(() => issue.VerifyCompletion(completion,
            CompletionVerificationOutcome.Approved, "Self approval.", "tech-1", Now.AddMinutes(2)));
        Assert.Equal(MaintenanceWorkStatus.PendingVerification, issue.WorkStatus);
        Assert.Empty(completion.Verifications);
    }

    private static MaintenanceIssue CreateAssignedIssue()
    {
        var issue = new MaintenanceIssue("MI-2026-ABCDE234", "Synthetic maintenance task", "routine",
            "Synthetic test priority.", "reviewer-1", Now);
        issue.Assign("tech-1", "reviewer-1", "Synthetic test assignment.", Now);
        return issue;
    }
}
