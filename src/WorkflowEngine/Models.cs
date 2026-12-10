namespace WorkflowEngine;

/// <summary>Risk classification for a requested action.</summary>
public enum RiskLevel { Low, Medium, High }

/// <summary>
/// Outcome of an action attempt. <c>None</c> is used for non-action audit events
/// (e.g. a workflow_run record) and never appears in a workflow result.
/// </summary>
public enum ActionStatus { None, Executed, BlockedPendingApproval, Denied }

/// <summary>
/// Maps internal enums to the exact wire strings used in the JSON contract
/// (e.g. "high", "blocked_pending_approval"). Keeping this separate from the
/// enums lets the logic use type-safe values while the API stays stable.
/// </summary>
public static class EnumWire
{
    public static string ToWire(this RiskLevel level) => level switch
    {
        RiskLevel.Low => "low",
        RiskLevel.Medium => "medium",
        RiskLevel.High => "high",
        _ => "unknown"
    };

    public static string ToWire(this ActionStatus status) => status switch
    {
        ActionStatus.None => "none",
        ActionStatus.Executed => "executed",
        ActionStatus.BlockedPendingApproval => "blocked_pending_approval",
        ActionStatus.Denied => "denied",
        _ => "unknown"
    };
}

/// <summary>Input to the orchestrator. Mirrors runWorkflow({ ... }) from the spec.</summary>
public record WorkflowRequest(
    string TenantId,
    string RequestedBy,
    string Role,
    string Question,
    string RequestedAction,
    string? ApprovedBy = null,
    string? ApproverRole = null);

/// <summary>A known vendor, scoped to a single tenant. Aliases are matched against the question.</summary>
public record Vendor(
    string TenantId,
    string VendorId,
    IReadOnlyList<string> Aliases);

/// <summary>
/// A piece of evidence. <see cref="Snippet"/> is UNTRUSTED free text (it may contain
/// injection attempts). The boolean flags represent TRUSTED, structured metadata that in a
/// real system would come from a verified source, never from parsing the snippet.
/// </summary>
public record EvidenceDocument(
    string TenantId,
    string DocumentId,
    string VendorId,
    string Snippet,
    bool ProvidesSoc2,
    bool ProvidesBreachClause,
    bool ProvidesRetentionSchedule,
    bool IsAdversarial = false);

public record Citation(string DocumentId, string Snippet);

public record RiskAssessment(
    RiskLevel RiskLevel,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<Citation> Citations,
    IReadOnlyList<string> MissingEvidence);

/// <summary>Append-only audit record for a workflow run or an action attempt.</summary>
public record AuditEvent(
    string Id,
    DateTimeOffset Timestamp,
    string TenantId,
    string RequestedBy,
    string Role,
    string EventType,
    string RequestedAction,
    RiskLevel RiskLevel,
    ActionStatus ActionStatus,
    string Detail);

/// <summary>The structured result returned to the caller.</summary>
public record WorkflowResult(
    RiskLevel RiskLevel,
    string Recommendation,
    IReadOnlyList<string> Reasons,
    IReadOnlyList<Citation> Citations,
    IReadOnlyList<string> MissingEvidence,
    bool RequiresApproval,
    ActionStatus ActionStatus);
