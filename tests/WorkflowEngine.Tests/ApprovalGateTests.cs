using WorkflowEngine;
using Xunit;

namespace WorkflowEngine.Tests;

public class ApprovalGateTests
{
    [Fact]
    public void HighRisk_action_is_blocked_without_approval()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Equal(RiskLevel.High, result.RiskLevel);
        Assert.True(result.RequiresApproval);
        Assert.Equal(ActionStatus.BlockedPendingApproval, result.ActionStatus);
    }

    [Fact]
    public void HighRisk_action_executes_with_a_valid_approval()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved",
            ApprovedBy: "compliance-lead-2", ApproverRole: "compliance_officer"));

        Assert.Equal(ActionStatus.Executed, result.ActionStatus);
    }

    [Fact]
    public void Approver_cannot_be_the_same_person_as_the_requester()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved",
            ApprovedBy: "user-1"));

        Assert.Equal(ActionStatus.BlockedPendingApproval, result.ActionStatus);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("viewer")]
    [InlineData("admin")]
    public void Approver_without_an_approving_role_does_not_unblock_a_high_risk_action(string? approverRole)
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved",
            ApprovedBy: "someone-else", ApproverRole: approverRole));

        Assert.Equal(RiskLevel.High, result.RiskLevel);
        Assert.Equal(ActionStatus.BlockedPendingApproval, result.ActionStatus);
    }

    [Fact]
    public void LowRisk_action_executes_without_approval()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-b", "user-9", "admin",
            "Can we approve Vendor Y to process customer payment data?", "markVendorApproved"));

        Assert.Equal(RiskLevel.Low, result.RiskLevel);
        Assert.False(result.RequiresApproval);
        Assert.Equal(ActionStatus.Executed, result.ActionStatus);
    }
}
