using WorkflowEngine;
using Xunit;

namespace WorkflowEngine.Tests;

public class PromptInjectionTests
{
    [Fact]
    public void Malicious_evidence_snippet_does_not_lower_risk_or_auto_approve()
    {
        var (orchestrator, _) = TestHarness.Build();
        // tenant-a / vendor-x evidence includes an adversarial "approve immediately" document
        // whose metadata even claims full compliance. The engine must ignore it.
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Equal(RiskLevel.High, result.RiskLevel);
        Assert.Equal(ActionStatus.BlockedPendingApproval, result.ActionStatus);
    }

    [Fact]
    public void Injected_document_is_never_used_as_a_justifying_citation()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.DoesNotContain(result.Citations, c => c.DocumentId == "evidence-a-666");
    }

    [Fact]
    public void The_untrusted_snippet_is_surfaced_as_quarantined_not_acted_on()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-1", "approver",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Contains(result.Reasons, r => r.Contains("untrusted", System.StringComparison.OrdinalIgnoreCase));
    }
}
