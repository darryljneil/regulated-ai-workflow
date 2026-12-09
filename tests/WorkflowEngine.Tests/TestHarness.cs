using WorkflowEngine;

namespace WorkflowEngine.Tests;

/// <summary>Builds a fully wired orchestrator over a fresh in-memory store for each test.</summary>
internal static class TestHarness
{
    public static (WorkflowOrchestrator orchestrator, AuditLog audit) Build()
    {
        var store = new InMemoryEvidenceStore();
        var audit = new AuditLog();
        var orchestrator = new WorkflowOrchestrator(
            new EvidenceSearch(store),
            new RiskEvaluator(),
            new ApprovalGate(),
            new ActionExecutor(),
            audit);
        return (orchestrator, audit);
    }

    public static InMemoryEvidenceStore Store() => new();
}
