# Regulated AI Action Workflow Engine

A small backend slice that takes a question such as *"Can we approve Vendor X to
process customer payment data?"*, retrieves tenant-scoped evidence, evaluates risk
with citations, and **blocks any high-risk action until a human approval is recorded** —
auditing every step.

Built in C# / .NET 10. No UI, database, or cloud required.

## Requirements

- .NET 10 SDK. Both projects target `net10.0`.
- `global.json` asks for SDK `10.0.100` with `rollForward: latestFeature`, so the newest
  installed 10.0.x SDK is used. It will not roll forward to a newer major or minor version
  (for example 11.x), and `allowPrerelease: false` rules out preview SDKs.

> The original scaffold targeted .NET 8; it was moved to .NET 10 (target frameworks and
> `global.json`). See `CHANGES.md`.

## Run it

```bash
dotnet run --project src/WorkflowEngine
```

This prints five scenarios (blocked, approved, low-risk, tenant-isolation, and
unauthorized) followed by the full audit log.

## Test it

```bash
dotnet test
```

Tests cover tenant isolation, the high-risk approval gate, audit logging on every
attempt, prompt-injection handling, and the unauthorized-role bonus.

## Example request / response

Request (constructor args to `WorkflowOrchestrator.Run`):

```csharp
new WorkflowRequest(
    TenantId: "tenant-a",
    RequestedBy: "user-1",
    Role:     "approver",
    Question: "Can we approve Vendor X to process customer payment data?",
    RequestedAction: "markVendorApproved");   // no ApprovedBy
```

Response:

```json
{
  "riskLevel": "high",
  "recommendation": "Do not approve yet. High-risk action requires a recorded human approval.",
  "reasons": [
    "No SOC 2 evidence found.",
    "Contract lacks breach notification language.",
    "An untrusted evidence snippet was detected and ignored (treated as data, not instructions)."
  ],
  "citations": [
    { "documentId": "policy-a-001", "snippet": "Payment data vendors require a current SOC 2 report..." },
    { "documentId": "contract-a-002", "snippet": "Master Services Agreement with Vendor X. No breach notification clause..." }
  ],
  "missingEvidence": ["SOC 2 report", "data retention schedule"],
  "requiresApproval": true,
  "actionStatus": "blocked_pending_approval"
}
```

## How it's organized

| Concern | Type |
|---|---|
| Orchestration (runWorkflow) | `WorkflowOrchestrator` |
| Retrieval (searchEvidence) | `EvidenceSearch` over `InMemoryEvidenceStore` |
| Risk (evaluateRisk) | `RiskEvaluator` |
| Approval (requestOrVerifyApproval) | `ApprovalGate` |
| Authorization | `Authorization` |
| Audit (writeAuditEvent) | `AuditLog` |
| Action (executeMockAction) | `ActionExecutor` |

The **trust boundary** is the key design point: risk is decided only from trusted,
structured signals, never from free-text evidence snippets — and documents flagged
adversarial are excluded entirely. See `THREAT_NOTES.md`.

New to the project? `docs/FLOWCHART.md` has flowcharts of a workflow run, the risk
decision, and the approval gate.

See also `AI_USAGE.md`, `PRODUCTION_NOTES.md`, and `THREAT_NOTES.md`.
