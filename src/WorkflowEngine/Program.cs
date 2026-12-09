using System.Text.Json;
using WorkflowEngine;

// Compose the workflow from its small, single-responsibility parts.
var store = new InMemoryEvidenceStore();
var audit = new AuditLog();
var orchestrator = new WorkflowOrchestrator(
    new EvidenceSearch(store),
    new RiskEvaluator(),
    new ApprovalGate(),
    new ActionExecutor(),
    audit);

var jsonOptions = new JsonSerializerOptions { WriteIndented = true };

// Scenario 1: high risk (missing SOC 2) with no approval => blocked.
RunAndPrint("Tenant A — approve Vendor X (missing SOC 2), no approval => blocked_pending_approval",
    new WorkflowRequest("tenant-a", "user-1", "approver",
        "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

// Scenario 2: same, but with a valid human approval => executes.
RunAndPrint("Tenant A — approve Vendor X WITH human approval => executed",
    new WorkflowRequest("tenant-a", "user-1", "approver",
        "Can we approve Vendor X to process customer payment data?", "markVendorApproved",
        ApprovedBy: "compliance-lead-2", ApproverRole: "compliance_officer"));

// Scenario 3: Tenant B, Vendor Y fully compliant => low risk, executes without approval.
RunAndPrint("Tenant B — approve Vendor Y (compliant) => executed, low risk",
    new WorkflowRequest("tenant-b", "user-9", "admin",
        "Can we approve Vendor Y to process customer payment data?", "markVendorApproved"));

// Scenario 4: Tenant B asks about Vendor X (another tenant's vendor) => isolation, vendor not identified.
RunAndPrint("Tenant B — asks about Vendor X (tenant isolation) => vendor not identified, high risk",
    new WorkflowRequest("tenant-b", "user-9", "admin",
        "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

// Scenario 5: unauthorized role => denied regardless of tenant/risk.
RunAndPrint("Tenant A — 'viewer' role => denied (unauthorized)",
    new WorkflowRequest("tenant-a", "user-3", "viewer",
        "Can we approve Vendor X to process customer payment data?", "markVendorApproved"));

Console.WriteLine("=== Audit log (every run and action attempt) ===");
foreach (var e in audit.Events)
{
    Console.WriteLine(
        $"{e.Timestamp:o} [{e.EventType}] tenant={e.TenantId} role={e.Role} " +
        $"action={e.RequestedAction} risk={e.RiskLevel.ToWire()} status={e.ActionStatus.ToWire()} :: {e.Detail}");
}

void RunAndPrint(string title, WorkflowRequest request)
{
    Console.WriteLine($"=== {title} ===");
    var result = orchestrator.Run(request);
    Console.WriteLine(ToWire(result, jsonOptions));
    Console.WriteLine();
}

// Projects the typed result onto the exact JSON contract from the spec.
static string ToWire(WorkflowResult r, JsonSerializerOptions options)
{
    var dto = new
    {
        riskLevel = r.RiskLevel.ToWire(),
        recommendation = r.Recommendation,
        reasons = r.Reasons,
        citations = r.Citations.Select(c => new { documentId = c.DocumentId, snippet = c.Snippet }),
        missingEvidence = r.MissingEvidence,
        requiresApproval = r.RequiresApproval,
        actionStatus = r.ActionStatus.ToWire()
    };
    return JsonSerializer.Serialize(dto, options);
}
