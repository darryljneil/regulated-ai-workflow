using WorkflowEngine;
using Xunit;

namespace WorkflowEngine.Tests;

public class TenantIsolationTests
{
    [Fact]
    public void TenantA_cannot_read_TenantB_vendor_evidence()
    {
        var store = TestHarness.Store();
        // vendor-y belongs to tenant-b; tenant-a must get nothing.
        var docs = store.SearchEvidence("tenant-a", "vendor-y");
        Assert.Empty(docs);
    }

    [Fact]
    public void TenantB_cannot_read_TenantA_vendor_evidence()
    {
        var store = TestHarness.Store();
        // vendor-x belongs to tenant-a; tenant-b must get nothing.
        var docs = store.SearchEvidence("tenant-b", "vendor-x");
        Assert.Empty(docs);
    }

    [Fact]
    public void TenantB_cannot_resolve_TenantA_vendor_from_the_question()
    {
        var store = TestHarness.Store();
        var vendor = store.ResolveVendor("tenant-b", "Can we approve Vendor X to process customer payment data?");
        Assert.Null(vendor);
    }

    [Fact]
    public void Asking_about_another_tenants_vendor_fails_safe_to_high_risk()
    {
        var (orchestrator, _) = TestHarness.Build();
        var result = orchestrator.Run(new WorkflowRequest(
            "tenant-b", "user-9", "admin",
            "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

        Assert.Equal(RiskLevel.High, result.RiskLevel);
        Assert.Empty(result.Citations);
    }
}
