using WorkflowEngine;
using Xunit;

namespace WorkflowEngine.Tests;

public class AuthorizationTests
{
    [Fact]
    public void Unauthorized_role_cannot_execute_even_with_a_valid_tenant()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-a", "user-3", "viewer",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Equal(ActionStatus.Denied, result.ActionStatus);
    }

    [Theory]
    [InlineData(" admin ", true)]
    [InlineData("ADMIN", true)]
    [InlineData(" viewer ", false)]
    public void Role_checks_ignore_stray_spaces_and_letter_case(string role, bool expected)
    {
        Assert.Equal(expected, Authorization.CanExecuteAction(role));
    }

    [Fact]
    public void Unauthorized_role_is_denied_even_when_an_approval_is_supplied()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-b", "user-4", "viewer",
            "Can we approve Vendor Y to process customer payment data?", "markVendorApproved",
            ApprovedBy: "compliance-lead-2", ApproverRole: "compliance_officer"));

        Assert.Equal(ActionStatus.Denied, result.ActionStatus);
    }
}
