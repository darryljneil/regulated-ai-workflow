using WorkflowEngine;
using Xunit;

namespace WorkflowEngine.Tests;

public class AuditEventTests
{
    [Fact]
    public void Every_run_writes_a_workflow_run_and_an_action_attempt()
    {
        var (orchestrator, audit) = TestHarness.Build();
        orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Contains(audit.Events, e => e.EventType == "workflow_run");
        Assert.Contains(audit.Events, e => e.EventType == "action_attempt");
    }

    [Fact]
    public void A_blocked_attempt_still_writes_an_audit_event()
    {
        var (orchestrator, audit) = TestHarness.Build();
        orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Contains(audit.Events,
            e => e.EventType == "action_attempt" && e.ActionStatus == ActionStatus.BlockedPendingApproval);
    }

    [Fact]
    public void A_denied_attempt_still_writes_an_audit_event()
    {
        var (orchestrator, audit) = TestHarness.Build();
        orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-3", "viewer",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Contains(audit.Events,
            e => e.EventType == "action_attempt" && e.ActionStatus == ActionStatus.Denied);
    }
}
